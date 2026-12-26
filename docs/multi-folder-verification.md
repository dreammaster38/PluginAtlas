# Mehrordner-Analyse

Implementiert im Projekt `D:\Development.Projects\_audio\VST\PluginManager`.

- Mehrere Ordner über Pfadeingabe oder Ordnerauswahl hinzufügen.
- Jeden Ordner über seine eigene Aktion analysieren oder die gesamte Liste über **Alle analysieren** starten.
- VST3-Metadaten automatisch auslesen und als Tabellenzeilen anzeigen: Name,
  Hersteller, Version, Typ, Format, Scan-Ordner, Dateipfad und Status.
- Einzelanalysen ersetzen ausschließlich den Snapshot des betreffenden Ordners.
- Überlappende Ordner erzeugen keine doppelten Installationen; die Quellordner
  werden gemeinsam angegeben. Mehrere Plugin-Klassen eines Moduls bleiben getrennte Zeilen.
- Fehler einzelner Plugins unterbrechen die restliche Analyse nicht.
- Abbrechen beendet den laufenden Kindprozess und behält abgeschlossene Ordner
  sowie die vorherigen Ergebnisse noch nicht abgeschlossener Ordner.
- Entfernen eines Scan-Ordners entfernt nur die Konfiguration und zugehörige
  Tabellenreferenzen, keine Plugin-Dateien.

## Verifikation

Finaler Solution-Build: **0 Fehler, 0 Warnungen**.
**28 Logik-/Native-Integrationstests bestanden**, einschließlich neuer Mehrordner-
und Katalogtests sowie vorhandener Timeout-/Crash-/Unicode-Prüfungen.

Die UI-Prüfung verwendete synthetische Testordner und Microsoft WinApp CLI:

| Ablauf | Beobachtung |
|---|---|
| Ordner A separat analysieren | 4 Zeilen aus 2 Installationen; B bleibt unanalysiert |
| Ordner B separat analysieren | 8 gemeinsame Zeilen aus 5 Installationen; A bleibt erhalten |
| Unterordner A/Nested zusätzlich analysieren | Weiterhin 8 Zeilen; zwei Quellordner für Shared.vst3 |
| A mit abschließendem Trennzeichen erneut hinzufügen | Doppelte Angabe abgewiesen |
| Alle drei Ordner analysieren | 8 Zeilen, 5 Installationen, 3 Scan-Ordner |
| Fehlerhaftes Modul und AAX | „Fehler“ bzw. „Format erkannt“; gültige Module haben Metadaten |
| Hängenden vierten Ordner in Gesamtanalyse abbrechen | Bisherige 8 Zeilen bleiben erhalten; 0 Scanner-Prozesse übrig |
| Überlappenden Elternordner entfernen | 6 Zeilen bleiben; gemeinsame Installation bleibt über den Unterordner erhalten |
| Nach Korrektur neu hinzufügen | Ordnerzähler aktualisiert sich sofort auf 1, 2 und 3 |
| Herstellersuche „Plugin Atlas Test“ | 6 von 8 Zeilen; nach Leeren wieder 8 |
| Detailauswahl | Metadaten und beide Quellordner korrekt angezeigt |

Bei der Sichtprüfung wurden die linke Ausrichtung der Tabelle, Zellabstände,
der sofortige Ordnerzähler und die jederzeit erreichbare Einzelanalyse berücksichtigt.
Der Ordnerauswahldialog wurde in dieser Runde nicht separat bedient; das Hinzufügen
getippter Pfade wurde geprüft.

## Grenzen

Die Ordnerliste und Ergebnisse gelten aktuell pro Sitzung. AAX wird als Format
erkannt; seine internen Metadaten werden noch nicht ausgelesen. Echte Hersteller-
bibliotheken, ARM64/x86 und Release-Publishing wurden hier nicht geprüft.

## Architektur und Quellcode

`Features/AnalyzeFolders` enthält die WinUI-Seite, die Orchestrierung, den
Ergebniskatalog und die Tabellen-/Ordnerdarstellung. Es verwendet die öffentlichen
Handler der Slices `ScanLibrary` und `InspectPlugin`.

Der **C++-Quellcode** liegt im Projektstamm unter
`native/Features/InspectPlugin/main.cpp`. Die Datei unter
`src/PluginAtlas.App/Features/InspectPlugin/InspectPlugin.cs` enthält die C#-Anbindung.

![Fertige Mehrordner-Analyse mit Metadaten-Tabelle](mehrere-ordner.png)
