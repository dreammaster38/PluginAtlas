# UI-Prüfung: „VST3 analysieren“

Ergebnis: **bestanden**. Die Tests wurden im bereits geöffneten Plugin-Atlas-Fenster
(PID 56168, Fenster 1511728) über die Microsoft WinApp CLI ausgeführt.
Die Computer-Use-MCP-Verbindungen meldeten weiterhin `Transport closed`;
die lokale CLI konnte auf die bestehende Oberfläche zugreifen.

| Test | Beobachtung | Ergebnis |
|---|---|---|
| Ungültige VST3-Datei | Ladefehler 193 angezeigt, Analyseknopf wieder aktiv, App läuft weiter | Bestanden |
| Simulierter Scanner-Absturz | „Scanner ohne Ergebnis beendet (Exit-Code 42).“, Knopf wieder aktiv | Bestanden |
| Hängendes Plugin | Laufender Status angezeigt und Analyseknopf deaktiviert; Pfadfeld bleibt währenddessen bearbeitbar | Bestanden |
| Timeout | „Zeitlimit für die Analyse überschritten (15 Sekunden). Scanner beendet.“; Knopf wieder aktiv | Bestanden |
| Erfolgreiche Folgeanalyse | Beide Plugin-Klassen samt Hersteller, Version, Typ und ID nach den Fehlerfällen korrekt angezeigt | Bestanden |

Der gemessene Ablauf des Timeout-Tests einschließlich CLI-Aufrufen dauerte
15,48 Sekunden. Nach jedem Fehlerfall und nach der Folgeanalyse liefen
**0 Scanner-Prozesse**. Die App behielt während der Tests dieselbe PID.

Die Tests verwendeten ausschließlich synthetische Dateien: `InvalidFixture.vst3`
enthält Text; `CrashFixture.vst3` beendet den Kindprozess absichtlich mittels
`TerminateProcess` mit Code 42; `HangFixture.vst3` hängt in der Factory;
`MetadataFixture.vst3` liefert zwei Audio-Plugin-Klassen.
Ein echter Access-Violation-Absturz und reale Herstellerplugins wurden in dieser
UI-Prüfung nicht getestet. Codeänderungen waren nicht erforderlich.

## Sichtbare Ergebnisse

Ungültige Datei:

![Ladefehler bei ungültiger VST3-Datei](ui-invalid-plugin.png)

Simulierter Prozessabbruch:

![Fehlermeldung nach Scanner-Abbruch](ui-scanner-crash.png)

Timeout:

![Fehlermeldung nach 15 Sekunden](ui-scanner-timeout.png)

Erfolgreiche Folgeanalyse:

![Metadaten nach den Fehlerfällen](ui-analysis-recovery.png)
