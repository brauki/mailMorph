# Changelog / Versionshistorie

Alle relevanten Änderungen am Projekt **mailMorph** werden in diesem Dokument festgehalten.

## [v1.2.2] - 2026-10-01
### Hinzugefügt
- **Zielformat-spezifische Ordner- & Laufwerkssuche**:
  - Die rekursive Suche richtet sich nach dem gewählten Zielformat (bei Ziel EML werden nur `.msg` gefunden, bei Ziel MSG nur `.eml`).
  - Transparente Anzeige des aktiven Filters im Statusbalken während des Scans.
  - Dynamischer Filter im Dateiauswahldialog passend zum Zielformat.
- **Windows-Installer & Verteilung**:
  - Aktualisiertes Setup-Paket `mailMorph_Setup_1.2.2.exe` (Self-Contained x64, kein .NET SDK auf dem Zielrechner erforderlich).

### Geändert & Entfernt
- **Modus 'Auto (Entgegengesetzt)' entfernt**:
  - Vollständige Bereinigung des `TargetFormat.Auto`-Modus für eine klare, deterministische Trennung der Konvertierungsrichtungen.

---

## [v1.2.1] - 2026-09-25
### Hinzugefügt
- **Neues Modernes App-Icon (Holographic Energy Morph)**:
  - Hochwertiges 3D-Design mit leuchtendem, holografischem Briefumschlag und dynamischen Konvertierungs-Partikeln auf dunklem Titan-Rahmen.
  - Multi-Resolution `.ico`-Datei (`Assets/mailMorph.ico`) für `.exe`, Windows-Taskleiste und Desktop.
  - Integration von `Assets/AppIcon.png` im WPF-Fenster und direkt im Header der Benutzeroberfläche.

---

## [v1.2.0] - 2026-09-24
### Hinzugefügt
- **Wählbares Ausgabeverzeichnis**:
  - Konvertierte E-Mails können optional in einen separaten Zielordner ausgegeben werden.
  - Option zum Beibehalten der relativen Unterordnerstruktur bei rekursiven Scans.
- **Duplikat- / Überschreib-Strategie**:
  - Wählbar: *Überschreiben*, *Automatisch umbenennen (z. B. `Name (1).eml`)* oder *Überspringen*.
- **Massenverarbeitung & Multithreading**:
  - Parallele Ausführung über `Parallel.ForEachAsync` mit anpassbarem Worker-Slider (1 bis 16 Threads).
- **UI-Virtualisierung & Warteschlangen-Filter**:
  - `VirtualizingStackPanel` für flüssiges Scrollen selbst bei zehntausenden E-Mails.
  - Live-Volltextfilter über die Warteschlange nach Dateinamen und Ordnerpfaden.
- **Visueller Dateistatus & Fehler-Feedback**:
  - Live-Status-Icons pro Datei (⏳ Bereit, 🔍 Prüfen, ✔️ OK, ⚠️ Fehler, ⚙️ Konvertieren, ❌ Fehlgeschlagen).
  - Detaillierte Fehlerursache direkt an der jeweiligen Datei sichtbar.
- **Berichtsexport**:
  - Export aller Ergebnisse, Quell-/Zielpfade und Fehlergründe als `.csv` oder formatierte `.txt`-Datei.
- **Windows Explorer Kontextmenü-Integration**:
  - Checkbox zum Registrieren von mailMorph im Windows-Rechtsklick-Menü auf `.msg`, `.eml` und Ordner.
- **Automatisierte Testsuite**:
  - Unit- und Integrationstests mit `xUnit` (`mailMorph.Tests`).
- **MimeKit Upgrade**:
  - Upgrade auf `v4.18.1` zur Behebung aller NuGet-Sicherheitswarnungen.

---

## [v1.1.0] - 2026-09-24

### Hinzugefügt
- **Rekursive Ordner- & Laufwerkserkennung**:
  - Ganze Ordner oder Laufwerke können über den neuen Button *„Ordner / Laufwerk (rekursiv)...“* oder per Drag & Drop ausgewählt werden.
  - Automatische Suche nach `.msg`- und `.eml`-Dateien über alle Unterordner hinweg.
  - Schutz vor unberechtigten Systemordnern (`IgnoreInaccessible`).
- **Vorabprüfung (Simulation) vor der Konvertierung**:
  - Jede Datei wird vor dem Schreiben im Arbeitsspeicher (`MemoryStream`) vollständig validiert.
  - Bei fehlerhaften / korrupten Dateien bricht der Vorgang vorab ab und zeigt die betroffene Datei mit dem exakten Fehlergrund an.
  - Echte Konvertierung startet nur, wenn 100 % der Dateien fehlerfrei sind.
- **Projekt-Versionierung**:
  - Semantische Versionierung in `mailMorph.csproj` (AssemblyVersion, FileVersion, InformationalVersion).
  - Dynamisches Versions-Badge `v1.1.0` direkt in der App-Titelleiste.
- **Abbruch-Funktion (`CancellationToken`)**:
  - Laufende Konvertierungs- und Suchprozesse können jederzeit über *„Vorgang abbrechen“* gestoppt werden.

### Geändert & Optimiert
- **Architektur-Refactoring (MVVM)**:
  - Vollständige Entkopplung der Konvertierungslogik in `EmailConversionService`.
  - Trennung von UI und Business-Logik über `MainViewModel`, `ViewModelBase` und `RelayCommand`.
- **Bereinigung**:
  - Aufnahme von Build-Caches, Logs und temporären DBs in `.gitignore`.

---

## [v1.0.0] - 2026-01-02

### Initiale Veröffentlichung
- Konvertierung von Outlook `.msg`-Dateien nach `.eml`.
- Konvertierung von `.eml`-Dateien nach Outlook `.msg`.
- Drag & Drop Unterstützung für einzelne oder mehrere E-Mail-Dateien.
- Modernes Dark-Theme UI mit randlosem Design.
- Option zum automatischen Löschen der Quelldateien nach erfolgreicher Konvertierung.
- Fortschrittsbalken und Statusanzeige.
