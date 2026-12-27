# Copyright (c) 2026 Thomas Guenther
#
# This Source Code Form is subject to the terms of the Mozilla Public
# License, v. 2.0. If a copy of the MPL was not distributed with this
# file, You can obtain one at https://mozilla.org/MPL/2.0/.
#
# See the "License" section in README.md for details.

param([string]$Version = '1.0.0')
$ErrorActionPreference = 'Stop'
$app = Join-Path $PSScriptRoot 'src\PluginAtlas.App'
$publish = Join-Path $PSScriptRoot 'dist\publish'
$output = Join-Path $PSScriptRoot 'dist\setup'
if (Test-Path -LiteralPath $publish) { Remove-Item -LiteralPath $publish -Recurse -Force }

$options = @(
    '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-o', $publish
    '-p:Platform=x64', "-p:Version=$Version"
    # Ohne diese Option fehlen App.xbf und die .pri-Datei im Publish, und die App stürzt beim Start ab.
    '-p:EnableMsixTooling=true'
    # Die JSON-Dateien werden per Reflection gelesen, das verträgt kein Trimming.
    '-p:PublishTrimmed=false'
)
dotnet publish (Join-Path $app 'PluginAtlas.csproj') @options
if ($LASTEXITCODE) { throw 'Publish fehlgeschlagen.' }
foreach ($file in 'PluginAtlas.exe', 'PluginAtlas.pri', 'Native\PluginAtlas.Scanner.Native.exe', 'Native\VST3-SDK-LICENSE.txt', 'LICENSE.txt', 'THIRD-PARTY-NOTICES.txt') {
    if (!(Test-Path -LiteralPath (Join-Path $publish $file))) { throw "$file fehlt. Zuerst .\build-native.ps1 ausführen." }
}

# Lizenz- und Hinweisdateien der tatsächlich verwendeten Pakete beilegen.
$assets = Get-Content -Raw -LiteralPath (Join-Path $app 'obj\project.assets.json') | ConvertFrom-Json -AsHashtable
$packages = @($assets.libraries.Keys | Where-Object { $assets.libraries[$_].type -eq 'package' })
$packages += $assets.project.frameworks.Values.downloadDependencies | Where-Object { $_.name -like '*.Runtime.win-x64' } |
    ForEach-Object { "$($_.name)/$($_.version.Trim('[', ']').Split(',')[0])" }
foreach ($package in $packages) {
    $source = $assets.packageFolders.Keys | ForEach-Object { Join-Path $_ $package.ToLowerInvariant() } | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (!$source) { continue }
    $notices = Get-ChildItem -LiteralPath $source -File | Where-Object Name -Match '^(licen[sc]e|notice|third-?party-?notices)(\.(txt|md))?$'
    if (!$notices) { continue }
    $target = New-Item -ItemType Directory -Force (Join-Path $publish "licenses\$($package.Split('/')[0])")
    $notices | Copy-Item -Destination $target
}
if (!(Test-Path -LiteralPath (Join-Path $publish 'licenses\Microsoft.WindowsAppSDK'))) { throw 'Die Lizenzdateien der Microsoft-Pakete fehlen.' }

Push-Location $PSScriptRoot
try {
    dotnet tool restore
    if ($LASTEXITCODE) { throw 'vpk konnte nicht wiederhergestellt werden.' }
    # Die packId ist zugleich der Installationsordner unter %LocalAppData%.
    # Sie darf nicht 'PluginAtlas' heißen, dort liegen die Nutzerdaten.
    dotnet vpk pack --packId PluginAtlasApp --packVersion $Version --packTitle 'Plugin Atlas' --packAuthors 'Plugin Atlas' `
        --packDir $publish --mainExe PluginAtlas.exe --icon (Join-Path $app 'Assets\PluginAtlas.ico') --runtime win-x64 --outputDir $output
    if ($LASTEXITCODE) { throw 'Setup konnte nicht erstellt werden.' }
}
finally { Pop-Location }
Get-ChildItem -LiteralPath $output -Filter *Setup.exe
