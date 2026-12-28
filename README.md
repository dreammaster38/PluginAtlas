# Plugin Atlas

Plugin Atlas is a Windows app that shows which VST3 and AAX plug-ins are installed on your computer. It scans your plug-in folders, reads name, vendor, version and type from every VST3 plug-in, and lists everything in one searchable table.

It also supplies the list of installed instruments to its companion app, [Composer Atlas](https://github.com/dreammaster38/ComposerAtlas), which builds templates for Cubase Pro from them. See [Working with Composer Atlas](#working-with-composer-atlas).

**[Download the latest release](https://github.com/dreammaster38/PluginAtlas/releases/latest)**

![Plugin table filtered by vendor, with the details and preview image of the selected synthesizer](docs/images/library.png)

## Contents

- [Installation](#installation)
- [Quick start](#quick-start)
- [Features](#features)
- [Working with Composer Atlas](#working-with-composer-atlas)
- [Limitations](#limitations)
- [Development](#development)
- [License](#license)

## Installation

Plugin Atlas runs on 64-bit Windows (x64), version 10 1809 or later.

1. Open the [latest release](https://github.com/dreammaster38/PluginAtlas/releases/latest).
2. Download and run `PluginAtlasApp-win-Setup.exe`. To use the app without installing it, download `PluginAtlasApp-win-Portable.zip` instead.

The setup does not need administrator rights and installs to `%LocalAppData%\PluginAtlasApp`. It is not code-signed, so Windows SmartScreen may show a warning when you start it.

**Updates:** At startup, the installed app looks for a newer release on GitHub and downloads it in the background. You can then restart right away from the bar at the top. Otherwise, the update is installed the next time you open the app. After an update, the app shows once what is new.

**Your data:** Settings, analysis results and confirmed product matches are stored in `%LocalAppData%\PluginAtlas`. They are kept when you uninstall the app.

## Quick start

1. Open **Settings** and check the scan folders. The standard VST3 and AAX folders of all fixed drives are already listed.
2. Go back to the library and select **Analyze all**.
3. Search, filter or sort the table, then select an entry to see its details.

## Features

### Scan your plug-in folders

- Finds `.vst3` and `.aaxplugin` files and bundles. The contents of a bundle are not counted a second time.
- Analyzes one folder with **Analyze** or every folder with **Analyze all**. Analyzing a single folder only replaces the results of that folder.
- Counts each installation once, even if scan folders overlap.
- Shows progress while it works. **Cancel** stops the analysis and keeps the folders that are already finished.
- Saves the results, so the table is filled again when you next open the app.
- Lists the plug-ins that are new, changed or removed since the previous analysis. Select **Show changes** below the table.
- Skips junctions and links, and reports them along with folders it cannot access.

### Read VST3 metadata

- Reads name, vendor, version, class ID and subcategories from each VST3 plug-in and marks it as an instrument or effect.
- Lists each plug-in separately if one file contains several.
- Checks each plug-in file in a separate process. If a plug-in crashes, or does not respond within 15 seconds, the error appears in the table and the analysis continues with the next one.
- Reuses the saved result when the files of a plug-in have not changed. Plug-ins that failed are tried again.
- Checks a single plug-in again with **Analyze VST3**, even if its files have not changed.

The scanner only asks a plug-in what it contains. It does not create a plug-in instance or process audio.

### Search, filter and sort

- Searches by name, vendor, type or path.
- Shows all formats, only VST3 or only AAX.
- Filters and sorts every column: name, format, vendor, version, type, scan folders, file path and status.
- Exports the entries shown in the table to an Excel file (`.xlsx`) with **Export to Excel**. The file has one row for each plug-in in each installation.

### See the details

Select an entry to see its installations with size, path and scan folder, together with the metadata of the plug-in. If a VST3 bundle includes a preview image, it is shown as well. You can show an installation in Explorer or copy its path.

### Match VST3 and AAX versions

Many products are installed as both VST3 and AAX. Plugin Atlas suggests possible matches based on the name. You decide whether they belong together: **Confirm match** links them, and **Unlink AAX** separates them again. Your decisions are saved.

![Details of a VST3 instrument with a suggested AAX match](docs/images/matching.png)

### Shelve AAX plug-ins

If you no longer need the AAX version of a plug-in, you can take it out of Pro Tools without uninstalling anything.

- **AAX → Shelve AAX…** lists the AAX plug-ins shown in the table. Select the ones you want to shelve. The list shows which of them have a confirmed VST3 match. You can also shelve a single plug-in from its details.
- Shelved plug-ins are moved from `Plug-Ins` to the folder `Plug-Ins (Unused)` next to it. Pro Tools does not load them from there. Nothing is deleted, so this does not free up disk space.
- **AAX → Restore shelved AAX…** moves them back to their original location. It also finds plug-ins that were already in `Plug-Ins (Unused)`.
- Existing plug-ins are never overwritten.

Close Pro Tools first. Windows asks for administrator rights if the folder is protected, which is the case for the standard folder. An installer or update can put a shelved plug-in back into `Plug-Ins`.

![Dialog for shelving AAX plug-ins, with their VST3 matches and a note about unconfirmed ones](docs/images/shelve.png)

### Settings

- Add or remove scan folders. Removing a folder from the list does not delete any files.
- **Find standard folders** adds the standard VST3 and AAX folders of all fixed drives that are missing from the list.
- Use the app in English, German, French or Spanish, or follow the Windows language.
- Choose a light or dark appearance, or follow Windows.

The **About** page shows the installed version, the copyright and the licenses, with links to the release notes and the source code.

![Settings with language, appearance and scan folders](docs/images/settings.png)

### Keyboard and screen readers

Plugin Atlas is designed to work with the keyboard and screen readers: plug-ins are read with their name, format and other details, results are announced, and the keyboard focus stays in a useful place after an action.

## Working with Composer Atlas

[Composer Atlas](https://github.com/dreammaster38/ComposerAtlas) creates reusable templates for Cubase Pro. Plugin Atlas tells it which VST3 instruments and effects are installed:

1. Analyze your folders in Plugin Atlas. It saves the VST3 instruments and effects it finds to `%LocalAppData%\PluginAtlas\instrument-inventory.json`.
2. Switch to Composer Atlas. The instruments appear there in **Quick pick** and in the patch library under **Plugin Atlas · VST3**. The effects appear under **Routing → Insert effects…**.
3. Run the analysis again after you install or remove plug-ins.

Version 1.1.0 and earlier passed on instruments only. After updating, analyze your folders once so that the effects appear in Composer Atlas.

![Plugin Atlas table filtered to effects, with the details of the selected effect](docs/images/effects.png)

![Composer Atlas dialog for adding the effects found by Plugin Atlas to a track](docs/images/composer-atlas-effects.png)

Both apps have their own setup and can be used separately. Without Plugin Atlas, Composer Atlas still offers the libraries it supports directly, but not your other VST3 instruments. AAX plug-ins are not passed on.

**Do you need Cubase?** Not for Plugin Atlas, which works without a DAW. Composer Atlas exports track archives, which only Cubase Pro can import. Cubase Artist, Elements, AI and LE do not support them. See [Cubase compatibility](https://github.com/dreammaster38/ComposerAtlas#cubase-compatibility) for details.

## Limitations

- AAX plug-ins are found, but their vendor, version and type are not read.
- VST2 plug-ins are not detected.
- After a restart, the table shows the last analysis. Changes made since then appear only after a new analysis.
- Plugin Atlas does not delete or uninstall plug-ins. Only AAX plug-ins can be shelved, and only from a folder named `Plug-Ins`.
- Only x64 plug-ins are supported. ARM64 and x86 are not.
- Running the scanner in a separate process protects the app from crashes. It is not a security sandbox: loading a plug-in runs that plug-in's code.

## Development

Plugin Atlas is written in C# with .NET 11, WinUI 3 and Windows App SDK 2.7.2. The scanner is a separate C++ program based on the Steinberg VST3 SDK.

### Prerequisites

- .NET SDK 11.0.101 or a later 11.0.1xx patch
- Visual Studio 2026 with the WinUI and C++ build tools
- Windows SDK
- Git
- CMake 3.25 or later, for example the version included with Visual Studio

### Build and run

```powershell
# Once, and after changes to the native scanner:
.\build-native.ps1

dotnet build PluginAtlas.slnx -p:Platform=x64 -m:1
dotnet run --project src/PluginAtlas.App/PluginAtlas.csproj -p:Platform=x64
```

`build-native.ps1` downloads the VST3 SDK to `.cache/vst3sdk`, verifies the pinned commit and builds the x64 scanner. To use an existing checkout or a specific CMake, pass `-SdkRoot <path>` or `-CMake <path to cmake.exe>`. The checkout needs the submodules `base`, `cmake`, `pluginterfaces` and `public.sdk`.

The script copies the scanner and the SDK license to `src/PluginAtlas.App/Native`, and the .NET build includes them in the app output. The MSVC runtime is linked statically. The app is unpackaged and ships with the Windows App SDK runtime. `NuGet.Config` limits the package sources to nuget.org.

### Tests

The tests only use synthetic plug-in modules that are built from this repository.

```powershell
.\build-native.ps1 -IncludeTests
dotnet run --project tests/PluginAtlas.FeatureChecks -- native/build/Release
```

They cover discovery and bundle boundaries, several plug-in classes per module, Unicode metadata and paths, JSON escaping, type detection, invalid modules, a missing scanner, crashes, timeouts and cancellation. They also check that no scanner process is left running after a timeout or cancellation. Further tests cover settings, saved results, the Excel export, shelving AAX plug-ins and the release notes after an update.

### Build the setup

```powershell
.\build-setup.ps1 -Version 1.0.0
```

This needs the native scanner from `build-native.ps1`. [Velopack](https://velopack.io) creates `dist/setup/PluginAtlasApp-win-Setup.exe`.

### Publish a release

First, describe the new version in [CHANGELOG.md](CHANGELOG.md) under a heading like `## 1.0.1`. The app shows this text after the update. Without an entry for the version, no dialog appears.

A version tag starts the [release workflow](.github/workflows/release.yml). It builds and tests the app, then publishes a release with the setup and a portable ZIP file. Starting the workflow manually under **Actions** only stores a test setup as an artifact.

```powershell
git tag v1.0.1
git push origin v1.0.1
```

### Code structure

The code follows a vertical slice architecture. Each slice contains one use case with its contracts and implementation. There are no generic core, service or repository layers.

```text
src/PluginAtlas.App/
  App.xaml(.cs)               Application entry point
  MainWindow.xaml(.cs)        Shell and navigation
  Features/
    AnalyzeFolders/           Library page, analysis workflow and combined results
    ScanLibrary/              Finds plug-in files and bundles
    InspectPlugin/            Runs the scanner and reads its results
    ShelveAaxPlugins/         Moves AAX plug-ins out of Pro Tools and back
    Settings/                 Language, appearance and scan folders
    ShowAbout/                Version, copyright and licenses
    UpdateApp/                Checks for and installs app updates
    ShowWhatsNew/             Shows the release notes once after an update
native/
  Features/InspectPlugin/     Reads the VST3 factory in a separate process
  tests/                      Synthetic VST3 test modules
tests/PluginAtlas.FeatureChecks/
                              .NET and native integration tests
```

`InstalledModule` and `PluginClass` are separate because one file can contain several plug-ins.

### Scanner interface

```text
PluginAtlas.Scanner.Native.exe --plugin <absolute VST3 path> --output <result file>
```

Each process inspects one module. The result is UTF-8 JSON with `protocolVersion: 1`, `modulePath`, `vendor` and `classes`, plus `error` if loading failed. It is written to a separate file so that console output from a plug-in cannot damage it.

| Exit code | Meaning |
| --- | --- |
| 0 | Success |
| 1 | The module could not be loaded |
| 2 | Invalid arguments |
| 3 | Unexpected error |

A crash can return other codes. The app checks the protocol version, module path and required fields, limits results to 4 MiB and removes the temporary files. The 15-second limit covers loading, reading and unloading.

### Further information

- [Multi-folder verification](docs/multi-folder-verification.md) (in German)
- [Steinberg VST3 SDK](https://github.com/steinbergmedia/vst3sdk), version 3.8.1, commit `3cdf9ca5d1f5b1b21e0a86832aa4abe55607bd96`, MIT license
- [Windows App SDK](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads)
- [Get started with WinUI](https://learn.microsoft.com/en-us/windows/apps/get-started/start-here)

## License

Copyright (c) 2026 Thomas Guenther

This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0. If a copy of the MPL was not distributed with this file, You can obtain one at https://mozilla.org/MPL/2.0/. This notice applies to all files in this repository unless stated otherwise. The source files carry the notice as well and refer to this section.

In short: you may use, modify and share Plugin Atlas, also commercially. If you distribute a modified version, you must make the source code of the changed files available under the same license. The [license text](LICENSE) is what counts.

If you improve something, I'd be happy if you shared it back as a [pull request](CONTRIBUTING.md). This is a request, not a requirement.

The components used by the app have their own licenses, listed in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
