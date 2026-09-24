# mailMorph

**mailMorph** ist eine moderne, hochperformante WPF-Desktopanwendung (.NET 8.0) für Windows zur nahtlosen bidirektionalen Konvertierung zwischen Outlook **MSG**- und Standard **EML**-Dateien.

---

## Features

- **Bidirektionale Konvertierung**:
  - `MSG → EML` (via *MsgReader* & *MimeKit*)
  - `EML → MSG` (via *MimeKit* & *MsgKit*)
  - Modus: Auto (Entgegengesetzt), Nur EML, Nur MSG.
- **Rekursive Ordner- & Laufwerksauswahl**:
  - Ganze Ordnerbäume oder Laufwerke per Drag & Drop oder Auswahldialog rekursiv einlesen.
  - Optionales Beibehalten der relativen Unterordnerstruktur im Ausgabeverzeichnis.
- **Massenverarbeitung & Multithreading**:
  - Parallele Konvertierung mit konfigurierbaren Worker-Threads (1 bis 16 Threads).
- **Zwei-Phasen-Konvertierung (Simulation & Validierung)**:
  - In-Memory Validierung vor dem physischen Schreiben.
  - Verhinderung von Datenverlust und automatisches Abfangen fehlerhafter E-Mails.
- **Race-Condition-Schutz & Dateisperren-Resilienz**:
  - Vorab deterministische Kollisionsprüfung gegen gleichnamige Dateien im selben Verzeichnis.
  - Speicherbasierte Pufferung (`MemoryStream`) ohne verbleibende Dateihandles.
  - Automatischer exponentieller Retry gegen kurzzeitige Sperren durch Antivirenscanner oder Windows Indexer.
- **Duplikat-Strategien**:
  - *Überschreiben*, *Automatisch umbenennen (z. B. `Datei (1).eml`)* oder *Überspringen*.
- **UI-Virtualisierung & Live-Filterung**:
  - Flüssiges Scrollen selbst bei zehntausenden E-Mails via `VirtualizingStackPanel`.
  - Sofortsuche/Filterung der Warteschlange nach Dateinamen oder Pfaden.
- **Berichtsexport**:
  - Export vollständiger Konvertierungsberichte als CSV (inkl. Schutz vor Formula-Injection) oder strukturierter Textbericht.
- **Windows Explorer Integration**:
  - Optionales Kontextmenü per Rechtsklick auf `.msg`, `.eml` und Ordner.
- **Dark Theme UI**:
  - Abgerundetes rahmenloses Dark-Theme mit dynamischen Titelleisten-Schaltflächen und modernem Dropdown-Design.
- **Automatisierte Testsuite**:
  - Integrierte xUnit-Tests zur Verifikation der Konvertierungs- und Serialisierungslogik.

---

## Systemvoraussetzungen

- **Betriebssystem**: Windows 10 / Windows 11
- **Laufzeitumgebung / SDK**: .NET 8.0 Windows Desktop SDK

---

## Schnellstart

### Build & Ausführung

```powershell
# Repository klonen
git clone https://github.com/brauki/mailMorph.git
cd mailMorph

# Projekt bauen
dotnet build

# Tests ausführen
dotnet test tests/mailMorph.Tests/mailMorph.Tests.csproj

# Anwendung starten
dotnet run
```

---

## Projektstruktur

```
mailMorph/
├── Converters/                 # XAML Value Converters
├── Models/                     # Datenmodelle (EmailFileItem, TargetFormat, etc.)
├── Services/                   # EmailConversionService, ExplorerIntegrationService
├── ViewModels/                 # MVVM ViewModels (MainViewModel, RelayCommand)
├── Views/                      # Zusätzliche Fenster (ChangelogWindow)
├── tests/                      # xUnit Testsuite (mailMorph.Tests)
├── App.xaml / App.xaml.cs      # WPF App Lifecycle & CLI-Argumente
├── MainWindow.xaml / .cs       # Haupt-UI & Drag & Drop Handling
└── CHANGELOG.md                # Versionshistorie
```

---

## Lizenz & Autor

- **Autor**: Thomas Braukmann
- **Version**: 1.2.0
