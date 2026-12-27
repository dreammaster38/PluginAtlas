// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

using PluginAtlas.Localization;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PluginAtlas.Features.InspectPlugin;

public sealed record InspectPluginRequest(string ModulePath);
public sealed record PluginClass(string ClassId, string Name, string Vendor, string Version,
    string Category, string[] SubCategories)
{
    internal PluginType Type => SubCategories.Contains("Instrument", StringComparer.OrdinalIgnoreCase)
        ? PluginType.Instrument : SubCategories.Contains("Fx", StringComparer.OrdinalIgnoreCase) ? PluginType.Effect : PluginType.Unknown;

    [JsonIgnore]
    public string Kind => Type switch
    {
        PluginType.Instrument => UiText.Get("Instrument"),
        PluginType.Effect => UiText.Get("Effect"),
        _ => UiText.Get("UnknownType")
    };
}

internal enum PluginType
{
    Unknown,
    Instrument,
    Effect
}
public sealed record InspectPluginResult(IReadOnlyList<PluginClass> Plugins, string? Error = null);

public sealed class InspectPluginHandler(string? scannerPath = null, TimeSpan? timeout = null)
{
    private readonly string _scannerPath = scannerPath ?? Path.Combine(AppContext.BaseDirectory,
        "Native", "PluginAtlas.Scanner.Native.exe");
    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromSeconds(15);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private sealed record NativeResponse(int ProtocolVersion, string? ModulePath, string? Vendor,
        List<PluginClass>? Classes, string? Error);

    public async Task<InspectPluginResult> HandleAsync(InspectPluginRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.Equals(Path.GetExtension(request.ModulePath), ".vst3", StringComparison.OrdinalIgnoreCase))
            return new([], UiText.Get("Vst3Only"));
        if (!File.Exists(_scannerPath))
            return new([], UiText.Get("MissingScanner"));

        var tempFolder = Path.Combine(Path.GetTempPath(), "PluginAtlas", Guid.NewGuid().ToString("N"));
        var output = Path.Combine(tempFolder, "result.json");
        try
        {
            var modulePath = Path.GetFullPath(request.ModulePath);
            Directory.CreateDirectory(tempFolder);
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo(_scannerPath)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    // JSON travels via a unique file: plugin console output cannot corrupt it.
                    ArgumentList = { "--plugin", modulePath, "--output", output }
                }
            };
            using var deadline = new CancellationTokenSource(_timeout);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
            if (!process.Start()) return new([], UiText.Get("ScannerStartFailed"));
            try
            {
                await process.WaitForExitAsync(linked.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { }
                using var stopDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                try { await process.WaitForExitAsync(stopDeadline.Token).ConfigureAwait(false); }
                catch (OperationCanceledException)
                {
                    return new([], UiText.Get("ScannerStopFailed"));
                }
                cancellationToken.ThrowIfCancellationRequested();
                return new([], UiText.Format("ScanTimeout", _timeout.TotalSeconds));
            }

            if (!File.Exists(output))
                return new([], UiText.Format("ScannerNoResult", process.ExitCode));
            if (new FileInfo(output).Length > 4 * 1024 * 1024)
                return new([], UiText.Get("ResultTooLarge"));
            var json = await File.ReadAllTextAsync(output, cancellationToken).ConfigureAwait(false);
            var response = JsonSerializer.Deserialize<NativeResponse>(json, JsonOptions);
            if (response?.ProtocolVersion != 1)
                return new([], UiText.Get("UnknownProtocol"));
            if (response.Error is not null)
                return new([], UiText.Format("PluginLoadFailed", response.Error));
            if (process.ExitCode != 0)
                return new([], UiText.Format("ScannerFailed", process.ExitCode));
            if (!string.Equals(response.ModulePath, modulePath, StringComparison.OrdinalIgnoreCase) ||
                response.Classes is null || response.Classes.Any(p => p is null ||
                    string.IsNullOrWhiteSpace(p.ClassId) || p.Name is null || p.Vendor is null ||
                    p.Version is null || p.Category != "Audio Module Class" || p.SubCategories is null ||
                    p.SubCategories.Any(s => s is null)))
                return new([], UiText.Get("InvalidResponse"));
            return new(response.Classes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or JsonException or ArgumentException)
        {
            return new([], UiText.Format("PluginAnalysisFailed", ex.Message));
        }
        finally
        {
            try
            {
                File.Delete(output);
                if (Directory.Exists(tempFolder)) Directory.Delete(tempFolder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
