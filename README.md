# Plugin Atlas

Windows-Plugin-Manager mit C#/.NET 11, WinUI 3, Windows App SDK 2.7.2
und einem separaten C++-Scanner auf Basis des Steinberg VST3 SDK.

## Starten

Voraussetzungen: .NET SDK 11.0.101 oder neuerer 11.0.1xx-Patch,
Visual Studio 2026 mit WinUI- und C++-Buildwerkzeugen, Windows SDK,
Git und CMake 3.25 oder neuer (z. B. das mit Visual Studio ausgelieferte CMake).

```powershell
# Einmalig bzw. nach Änderungen am nativen Scanner:
.\build-native.ps1

dotnet build PluginAtlas.slnx -p:Platform=x64 -m:1
dotnet run --project src/PluginAtlas.App/PluginAtlas.csproj -p:Platform=x64
```

`build-native.ps1` lädt das VST3 SDK nach `.cache/vst3sdk`, prüft den festgelegten
Commit und baut den x64-Scanner. Alternativ `-SdkRoot <vorhandener Checkout>`
und `-CMake <Pfad zu cmake.exe>` übergeben. Erforderliche SDK-Submodule:
`base`, `cmake`, `pluginterfaces`, `public.sdk`.
Der Scanner samt SDK-Lizenz wird nach `src/PluginAtlas.App/Native` kopiert;
der anschließende .NET-Build übernimmt diese Dateien in die App-Ausgabe.
Die MSVC-Runtime ist statisch gelinkt.

Die WinUI-App ist zunächst unpackaged; die Windows-App-SDK-Laufzeit wird lokal
mitkopiert. NuGet.Config beschränkt die Paketquellen dieser Solution auf nuget.org.

## Setup erstellen

```powershell
.\build-setup.ps1 -Version 1.0.0
```

Voraussetzung ist der native Scanner aus `build-native.ps1`. [Velopack](https://velopack.io) erzeugt
`dist/setup/PluginAtlasApp-win-Setup.exe`. Das Setup installiert ohne Administratorrechte nach `%LocalAppData%\PluginAtlasApp`. Einstellungen unter `%LocalAppData%\PluginAtlas` bleiben bei der Deinstallation erhalten.
Die installierte App sucht beim Start nach einem neueren GitHub-Release und lädt es im Hintergrund. Eine Leiste bietet den Neustart an, sonst wird die neue Version beim nächsten Start installiert.
Das Setup ist nicht signiert, SmartScreen kann deshalb beim Start warnen.

### Release auf GitHub

Ein Versions-Tag startet den Workflow [release.yml](.github/workflows/release.yml). Er baut, testet und veröffentlicht
ein Release mit Setup und portabler ZIP-Datei. Der manuelle Start unter **Actions** legt nur ein Test-Setup als Artefakt ab.

```powershell
git tag v1.0.1
git push origin v1.0.1
```

## Funktionen

- Mehrere Scan-Ordner hinzufügen, einzeln analysieren oder über „Alle analysieren“ zusammen starten.
- Gemeinsame, horizontal scrollbare Ergebnistabelle: Name, Hersteller, Version, Typ, Format, Scan-Ordner, Dateipfad und Status.
- Einzelanalyse ersetzt nur das Ergebnis dieses Ordners; überlappende Ordner erzeugen keine doppelten Installationen.
- Mehrere Plugin-Klassen eines Moduls erscheinen als eigene Tabellenzeilen. Entfernen eines Scan-Ordners löscht keine Dateien.
- Hintergrundanalyse, Fortschritt pro Ordner, Abbrechen, Suche, Formatfilter und Detailansicht.
- `.vst3`- und `.aaxplugin`-Dateien/Bundles finden; Bundle-Inhalte nicht doppelt zählen.
- Junctions/Verknüpfungen überspringen, Zugriffsfehler melden.
- Bei jeder Ordneranalyse automatisch die VST3-Factory auslesen; über **VST3 analysieren** einzelne Installationen erneut prüfen:
  Name, Hersteller, Version, Klassen-ID und Unterkategorien.
- Mehrere Audio-Plugin-Klassen pro Modul anzeigen; interne Controller ausfiltern.
- Instrument/Effekt anhand der vom Plugin gemeldeten Unterkategorien einordnen.
- Analyseprozess nach 15 Sekunden beenden; Plugin-Fehler und Timeouts erscheinen in der Tabelle, die übrigen Plugins werden weiter analysiert.
- Abbrechen beendet den laufenden Kindprozess und behält abgeschlossene Ordner sowie vorherige Ergebnisse noch nicht abgeschlossener Ordner.

Die Ordneranalyse findet zunächst Dateisystem-Kandidaten und lädt danach VST3-Module einzeln im nativen Kindprozess. Dieser fragt die Factory
ab, ohne Audio zu verarbeiten oder Plugin-Instanzen zu erzeugen. Prozessisolation
fängt Abstürze/Hänger für die Oberfläche ab; sie ist keine Sicherheits-Sandbox.

## Vertical Slice Architecture

```text
src/PluginAtlas.App/
  App.xaml(.cs)                         Anwendungseinstieg
  MainWindow.xaml(.cs)                  Shell und Navigation
  Features/
    AnalyzeFolders/
      AnalyzeFoldersPage.xaml(.cs)      Ordnerliste, gemeinsame Tabelle und UI-Ereignisse
      AnalyzeFolders.cs                Analyse-Orchestrierung und Fortschritt
      AnalysisCatalog.cs               Unabhängige Ordnerergebnisse und Zusammenführung
      PluginTableRow.cs / FolderEntry.cs Tabellenzeile und Ordnerstatus
    ScanLibrary/
      ScanLibrary.cs                    Scan-Request, Result und Handler
      InstalledModule.cs                Installation, noch keine Plugin-Klasse
    InspectPlugin/
      InspectPlugin.cs                  Analyse-Handler, Protokoll und Ergebnisse
native/
  CMakeLists.txt
  Features/InspectPlugin/main.cpp       SDK-Factory-Analyse im eigenen Prozess
  tests/                               Synthetische VST3-Testmodule
tests/PluginAtlas.FeatureChecks/         .NET-/Native-Integrationstests
```

Ein Slice bündelt seinen Anwendungsfall, seine Verträge und konkrete Umsetzung.
Der AnalyzeFolders-Slice ruft die öffentlichen Handler für Discovery (ScanLibrary) und Plugin-Inhalte (InspectPlugin) auf;
es gibt keine generischen Core-/Service-/Repository-Schichten.
`InstalledModule` und `PluginClass` bleiben getrennt: eine Datei kann mehrere
Plugins enthalten. Weitere Anwendungsfälle erhalten bei der Implementierung
eigene Slices, etwa `DisableInstallation` und `RestoreInstallation`.

## Native Prozessschnittstelle

```text
PluginAtlas.Scanner.Native.exe --plugin <absoluter VST3-Pfad> --output <Ergebnisdatei>
```

Ein Modul pro Prozess. Das Ergebnis ist UTF-8-JSON mit `protocolVersion: 1`,
`modulePath`, `vendor` und `classes`; bei Ladefehlern enthält es `error`.
Die separate Ergebnisdatei verhindert, dass Konsolenausgaben eines Plugins das
Protokoll beschädigen. Exit-Code 0 bedeutet Erfolg, 1 Ladefehler,
2 ungültige Argumente, 3 unerwarteter Fehler. Ein Absturz kann andere Codes liefern.
Die .NET-Seite prüft Protokollversion, Modulpfad und Pflichtfelder und begrenzt
Ergebnisse auf 4 MiB. Temporäre Ergebnisdateien werden wieder entfernt.
Ein Hänger beim Laden, Auslesen oder Entladen fällt unter dasselbe Zeitlimit.

## Tests

Die Tests verwenden ausschließlich selbst gebaute synthetische Module.

```powershell
.\build-native.ps1 -IncludeTests
dotnet run --project tests/PluginAtlas.FeatureChecks -- native/build/Release
```

Geprüft werden Discovery und Bundle-Grenzen, mehrere Plugin-Klassen,
Unicode-Metadaten und Unicode-Bundle-Pfade, JSON-Escaping, Typzuordnung,
ungültige Module, fehlender Scanner, Prozessabbruch, Timeout und Cancellation.
Nach Timeout/Cancellation dürfen keine Scanner-Kindprozesse zurückbleiben.

## Noch offen

- Unterstützung echter Herstellerbibliotheken breit testen; aktuell x64-Plugins.
- `moduleinfo.json` (JSON5) ohne Laden des Plugins auslesen.
- AAX-Inhaltsanalyse, VST2-Erkennung und Zuordnung gleicher Produkte über Formate.
- Deaktivieren/Wiederherstellen, Deinstallation, Persistenz und MSIX-Installer.
- Scan-Ordner werden unter Einstellungen verwaltet und dauerhaft gespeichert. Analyseergebnisse gelten pro Sitzung.
- ARM64/x86, Release-Publishing und Ordnerauswahldialog gesondert prüfen.

## Referenzen

- [Steinberg VST3 SDK](https://github.com/steinbergmedia/vst3sdk),
  Commit `3cdf9ca5d1f5b1b21e0a86832aa4abe55607bd96` (SDK 3.8.1), MIT-Lizenz.
- [Windows App SDK](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads)
- [WinUI-Einstieg](https://learn.microsoft.com/en-us/windows/apps/get-started/start-here)



Mehrordner-UI-Prüfung und Screenshot: [docs/multi-folder-verification.md](docs/multi-folder-verification.md).

