# mailMorph

**mailMorph** ist eine moderne, hochperformante WPF-Desktopanwendung (.NET 8.0) für Windows zur nahtlosen bidirektionalen Konvertierung zwischen Outlook **MSG**- und Standard **EML**-Dateien.

---

## Features

- **Gezielte Formatkonvertierung**:
  - `MSG → EML` (via *MsgReader* & *MimeKit*) – Konvertierung zu RFC 822 EML.
  - `EML → MSG` (via *MimeKit* & *MsgKit*) – Konvertierung zu Outlook Compound Message.
  - Eindeutige Zielformatauswahl: *Nur zu EML* oder *Nur zu MSG* (kein unklarer Mischbetrieb mehr).
- **Zielformat-spezifische Ordner- & Laufwerkssuche**:
  - Rekursive Ordner- und Laufwerkssuche richtet sich strikt nach dem eingestellten Zielformat.
  - Bei Ziel *Nur zu EML*: Es werden **nur `.msg`**-Dateien durchsucht, gefunden und in die Warteschlange geladen.
  - Bei Ziel *Nur zu MSG*: Es werden **nur `.eml`**-Dateien durchsucht, gefunden und in die Warteschlange geladen.
  - Dynamisch angepasste Dateifilter im Dateiauswahldialog.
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
- **Windows-Installer (Inno Setup)**:
  - Vorkonfiguriertes Inno Setup-Skript (`installer.iss`) für die einfache Installation als Standalone-Anwendung (Self-Contained x64).

---

## Systemvoraussetzungen

- **Betriebssystem**: Windows 10 / Windows 11 (x64)
- **Laufzeitumgebung / SDK**: .NET 8.0 Windows Desktop SDK (nur für Entwicklung/Build; die Setup-Version ist autark)

---

## Schnellstart

### Installation via Setup

Führen Sie einfach die Installationsdatei im Ordner `installer/` aus:
- `installer/mailMorph_Setup_1.2.2.exe`

### Build & Ausführung aus dem Quellcode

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

# Eigenständigen Windows-Installer kompilieren
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
iscc installer.iss
```

---

## Projektstruktur

```
mailMorph/
├── Assets/                     # Anwendungs-Icons (.ico, .png)
├── Converters/                 # XAML Value Converters
├── Models/                     # Datenmodelle (EmailFileItem, TargetFormat, etc.)
├── Services/                   # EmailConversionService, ExplorerIntegrationService
├── ViewModels/                 # MVVM ViewModels (MainViewModel, RelayCommand)
├── Views/                      # Zusätzliche Fenster (ChangelogWindow)
├── tests/                      # xUnit Testsuite (mailMorph.Tests)
├── installer/                  # Erstellte Windows Setup Executables
├── installer.iss               # Inno Setup Script
├── App.xaml / App.xaml.cs      # WPF App Lifecycle & CLI-Argumente
├── MainWindow.xaml / .cs       # Haupt-UI & Drag & Drop Handling
└── CHANGELOG.md                # Versionshistorie
```

---

## Lizenz & Autor

- **Autor**: Thomas Braukmann
- **Version**: 1.2.2
