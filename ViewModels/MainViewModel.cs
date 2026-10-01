using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;
using mailMorph.Models;
using mailMorph.Services;

namespace mailMorph.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly IEmailConversionService _conversionService;
    private CancellationTokenSource? _actionCts;

    private int _selectedTargetFormatIndex = 0;
    private int _selectedOverwriteStrategyIndex = 0;
    private bool _deleteAfterConversion;
    private bool _customOutputDirectoryEnabled;
    private string _customOutputDirectory = string.Empty;
    private bool _preserveSubfolderStructure = true;
    private int _maxParallelism = Environment.ProcessorCount > 1 ? Math.Min(Environment.ProcessorCount, 8) : 2;
    private bool _isExplorerIntegrationEnabled = ExplorerIntegrationService.IsRegistered();

    private string _searchFilter = string.Empty;
    private bool _isBusy;
    private bool _isScanning;
    private string _statusText = "Bereit";
    private double _progressValue;
    private double _progressMaximum = 1;

    public ObservableCollection<EmailFileItem> Files { get; } = [];
    public ICollectionView FilteredFiles { get; }

    public string AppVersion { get; } = GetApplicationVersion();

    public int SelectedTargetFormatIndex
    {
        get => _selectedTargetFormatIndex;
        set => SetProperty(ref _selectedTargetFormatIndex, value);
    }

    public int SelectedOverwriteStrategyIndex
    {
        get => _selectedOverwriteStrategyIndex;
        set => SetProperty(ref _selectedOverwriteStrategyIndex, value);
    }

    public bool DeleteAfterConversion
    {
        get => _deleteAfterConversion;
        set => SetProperty(ref _deleteAfterConversion, value);
    }

    public bool CustomOutputDirectoryEnabled
    {
        get => _customOutputDirectoryEnabled;
        set
        {
            if (SetProperty(ref _customOutputDirectoryEnabled, value))
            {
                OnPropertyChanged(nameof(CanSelectOutputFolder));
            }
        }
    }

    public string CustomOutputDirectory
    {
        get => _customOutputDirectory;
        set => SetProperty(ref _customOutputDirectory, value);
    }

    public bool PreserveSubfolderStructure
    {
        get => _preserveSubfolderStructure;
        set => SetProperty(ref _preserveSubfolderStructure, value);
    }

    public int MaxParallelism
    {
        get => _maxParallelism;
        set => SetProperty(ref _maxParallelism, Math.Max(1, Math.Min(32, value)));
    }

    public bool IsExplorerIntegrationEnabled
    {
        get => _isExplorerIntegrationEnabled;
        set
        {
            if (SetProperty(ref _isExplorerIntegrationEnabled, value))
            {
                ExplorerIntegrationService.SetRegistration(value);
            }
        }
    }

    public string SearchFilter
    {
        get => _searchFilter;
        set
        {
            if (SetProperty(ref _searchFilter, value))
            {
                FilteredFiles.Refresh();
            }
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(IsIdle));
                OnPropertyChanged(nameof(CanStartActions));
                OnPropertyChanged(nameof(CanCancel));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value))
            {
                OnPropertyChanged(nameof(IsIdle));
                OnPropertyChanged(nameof(CanStartActions));
                OnPropertyChanged(nameof(CanCancel));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool IsIdle => !IsBusy && !IsScanning;
    public bool CanStartActions => IsIdle && Files.Count > 0;
    public bool CanCancel => IsBusy || IsScanning;
    public bool CanSelectOutputFolder => IsIdle && CustomOutputDirectoryEnabled;

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public double ProgressValue
    {
        get => _progressValue;
        set => SetProperty(ref _progressValue, value);
    }

    public double ProgressMaximum
    {
        get => _progressMaximum;
        set => SetProperty(ref _progressMaximum, value);
    }

    public ICommand StartConversionCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand ClearListCommand { get; }
    public ICommand SelectOutputFolderCommand { get; }
    public ICommand ExportReportCommand { get; }

    public MainViewModel() : this(new EmailConversionService())
    {
    }

    public MainViewModel(IEmailConversionService conversionService)
    {
        _conversionService = conversionService;

        FilteredFiles = CollectionViewSource.GetDefaultView(Files);
        FilteredFiles.Filter = FilterFileItem;

        StartConversionCommand = new RelayCommand(async () => await RunWorkflowAsync(), () => CanStartActions);
        CancelCommand = new RelayCommand(CancelAction, () => CanCancel);
        ClearListCommand = new RelayCommand(ClearList, () => IsIdle && Files.Count > 0);
        SelectOutputFolderCommand = new RelayCommand(SelectOutputFolder, () => CanSelectOutputFolder);
        ExportReportCommand = new RelayCommand(ExportReport, () => IsIdle && Files.Count > 0);

        Files.CollectionChanged += (s, e) =>
        {
            OnPropertyChanged(nameof(CanStartActions));
            if (IsIdle)
            {
                StatusText = $"{Files.Count} Datei(en) in der Warteschlange";
            }
            CommandManager.InvalidateRequerySuggested();
        };
    }

    private bool FilterFileItem(object obj)
    {
        if (string.IsNullOrWhiteSpace(SearchFilter)) return true;
        if (obj is EmailFileItem item)
        {
            return item.Name.Contains(SearchFilter, StringComparison.OrdinalIgnoreCase) ||
                   item.DirectoryName.Contains(SearchFilter, StringComparison.OrdinalIgnoreCase);
        }
        return true;
    }

    public void AddFiles(IEnumerable<string> paths)
    {
        if (!IsIdle) return;

        var targetFormat = (TargetFormat)SelectedTargetFormatIndex;

        foreach (var path in paths)
        {
            var ext = Path.GetExtension(path)?.ToLowerInvariant();
            if (IsMatchingFormat(ext, targetFormat))
            {
                if (!Files.Any(f => string.Equals(f.FullPath, path, StringComparison.OrdinalIgnoreCase)))
                {
                    Files.Add(new EmailFileItem(new FileInfo(path)));
                }
            }
        }
    }

    private static bool IsMatchingFormat(string? extension, TargetFormat targetFormat)
    {
        if (extension == null) return false;

        return targetFormat switch
        {
            TargetFormat.MsgOnly => extension == ".eml",
            _ => extension == ".msg"
        };
    }

    public async Task AddFolderAsync(string folderPath)
    {
        if (!IsIdle || !Directory.Exists(folderPath)) return;

        IsScanning = true;
        var targetFormat = (TargetFormat)SelectedTargetFormatIndex;
        string formatHint = targetFormat == TargetFormat.MsgOnly ? " (Filter: nur .eml)" : " (Filter: nur .msg)";
        StatusText = $"Durchsuche Ordner rekursiv: {folderPath}{formatHint}...";
        _actionCts = new CancellationTokenSource();
        var token = _actionCts.Token;

        int addedCount = 0;

        try
        {
            await Task.Run(() =>
            {
                var enumOptions = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = true,
                    ReturnSpecialDirectories = false
                };

                var files = Directory.EnumerateFiles(folderPath, "*.*", enumOptions)
                    .Where(p =>
                    {
                        var ext = Path.GetExtension(p)?.ToLowerInvariant();
                        return IsMatchingFormat(ext, targetFormat);
                    });

                foreach (var filePath in files)
                {
                    if (token.IsCancellationRequested) break;

                    var localPath = filePath;
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        if (!Files.Any(f => string.Equals(f.FullPath, localPath, StringComparison.OrdinalIgnoreCase)))
                        {
                            Files.Add(new EmailFileItem(new FileInfo(localPath)));
                            addedCount++;
                        }
                    });
                }
            }, token);

            StatusText = $"{Files.Count} Dateien geladen ({addedCount} neu gefunden).";
        }
        catch (OperationCanceledException)
        {
            StatusText = $"Ordnersuche abgebrochen. {Files.Count} Dateien geladen.";
        }
        catch (Exception ex)
        {
            StatusText = $"Fehler beim Durchsuchen: {ex.Message}";
        }
        finally
        {
            _actionCts?.Dispose();
            _actionCts = null;
            IsScanning = false;
        }
    }

    private void SelectOutputFolder()
    {
        var folderDialog = new OpenFolderDialog
        {
            Title = "Zielverzeichnis für konvertierte E-Mails auswählen",
            Multiselect = false
        };

        if (folderDialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(folderDialog.FolderName))
        {
            CustomOutputDirectory = folderDialog.FolderName;
        }
    }

    private void ClearList()
    {
        if (!IsIdle) return;
        Files.Clear();
        ProgressValue = 0;
        StatusText = "Bereit für Konvertierung";
    }

    private void CancelAction()
    {
        if (_actionCts == null) return;
        StatusText = "Abbruch wird durchgeführt...";
        _actionCts.Cancel();
    }

    private async Task RunWorkflowAsync()
    {
        if (Files.Count == 0 || !IsIdle) return;

        IsBusy = true;
        _actionCts = new CancellationTokenSource();
        var token = _actionCts.Token;

        var targetFormat = (TargetFormat)SelectedTargetFormatIndex;
        var overwriteStrategy = (OverwriteStrategy)SelectedOverwriteStrategyIndex;
        var filesToProcess = Files.ToList();

        // PHASE 1: PARALLELE VORABPRÜFUNG (SIMULATION)
        ProgressMaximum = filesToProcess.Count;
        ProgressValue = 0;
        StatusText = "Führe parallele Vorabprüfung (Simulation) durch...";

        foreach (var item in filesToProcess)
        {
            item.Status = FileItemStatus.Simulating;
            item.ErrorMessage = null;
        }

        var simulationErrors = new List<(EmailFileItem File, string Error)>();
        var parallelOptions = new ParallelOptions
        {
            CancellationToken = token,
            MaxDegreeOfParallelism = MaxParallelism
        };

        try
        {
            await Parallel.ForEachAsync(filesToProcess, parallelOptions, async (item, ct) =>
            {
                try
                {
                    var simResult = await _conversionService.SimulateFileAsync(item.FileInfo, targetFormat, ct);
                    if (simResult.Success)
                    {
                        item.Status = FileItemStatus.SimulationSuccess;
                    }
                    else
                    {
                        item.Status = FileItemStatus.SimulationFailed;
                        item.ErrorMessage = simResult.ErrorMessage;
                        lock (simulationErrors)
                        {
                            simulationErrors.Add((item, simResult.ErrorMessage));
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    item.Status = FileItemStatus.SimulationFailed;
                    item.ErrorMessage = ex.Message;
                    lock (simulationErrors)
                    {
                        simulationErrors.Add((item, ex.Message));
                    }
                }
                finally
                {
                    Application.Current.Dispatcher.Invoke(() => ProgressValue++);
                }
            });
        }
        catch (OperationCanceledException)
        {
            StatusText = "Simulation abgebrochen.";
            IsBusy = false;
            return;
        }

        // Bei Fehlern in der Simulation sofort stoppen
        if (simulationErrors.Count > 0)
        {
            StatusText = $"Simulation fehlgeschlagen! {simulationErrors.Count} Datei(en) fehlerhaft.";

            var errorDetails = string.Join("\n\n", simulationErrors.Take(15).Select(e =>
                $"• {e.File.Name}\n  Pfad: {e.File.FullPath}\n  Grund: {e.Error}"));

            if (simulationErrors.Count > 15)
            {
                errorDetails += $"\n\n... und {simulationErrors.Count - 15} weitere Fehler.";
            }

            MessageBox.Show(
                $"Die Vorabprüfung hat Fehler ergeben!\n\nKonvertierung wird NICHT gestartet.\n\nBetroffene Dateien:\n\n{errorDetails}",
                "Vorabprüfung (Simulation) - Fehler gefunden",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            IsBusy = false;
            return;
        }

        // PHASE 2: PARALLELE ECHTE KONVERTIERUNG
        StatusText = "Vorabprüfung erfolgreich! Starte parallele Konvertierung...";
        ProgressValue = 0;
        int success = 0;
        int skipped = 0;
        int failed = 0;
        var conversionErrors = new List<string>();

        // Basis-Verzeichnis für relative Pfade bei Beibehaltung der Ordnerstruktur ermitteln
        string commonRoot = string.Empty;
        if (CustomOutputDirectoryEnabled && PreserveSubfolderStructure && !string.IsNullOrWhiteSpace(CustomOutputDirectory))
        {
            commonRoot = GetCommonRootPath(filesToProcess.Select(f => f.DirectoryName));
        }

        // Zielpfade vorab deterministisch und thread-sicher berechnen, um Race Conditions zu verhindern
        var plannedTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var itemPlan = new List<(EmailFileItem Item, string? TargetPath)>();

        foreach (var item in filesToProcess)
        {
            string? targetPath = DetermineTargetFilePath(item, targetFormat, commonRoot, overwriteStrategy, plannedTargets, filesToProcess);
            if (targetPath != null)
            {
                plannedTargets.Add(targetPath);
            }
            itemPlan.Add((item, targetPath));
        }

        try
        {
            await Parallel.ForEachAsync(itemPlan, parallelOptions, async (plan, ct) =>
            {
                var item = plan.Item;
                string? targetFilePath = plan.TargetPath;

                item.Status = FileItemStatus.Converting;

                try
                {
                    if (targetFilePath == null) // Skip strategy
                    {
                        item.Status = FileItemStatus.Skipped;
                        Interlocked.Increment(ref skipped);
                        return;
                    }

                    item.OutputPath = targetFilePath;
                    var result = await _conversionService.ConvertFileAsync(item.FileInfo, targetFormat, targetFilePath, ct);

                    if (result.Success)
                    {
                        item.Status = FileItemStatus.Success;
                        Interlocked.Increment(ref success);

                        if (DeleteAfterConversion)
                        {
                            try
                            {
                                File.Delete(item.FullPath);
                                Application.Current.Dispatcher.Invoke(() => Files.Remove(item));
                            }
                            catch (Exception ex)
                            {
                                Debug.WriteLine($"Failed to delete {item.FullPath}: {ex.Message}");
                            }
                        }
                    }
                    else
                    {
                        item.Status = FileItemStatus.Failed;
                        item.ErrorMessage = result.ErrorMessage;
                        Interlocked.Increment(ref failed);
                        lock (conversionErrors)
                        {
                            conversionErrors.Add($"{item.Name}: {result.ErrorMessage}");
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    item.Status = FileItemStatus.Failed;
                    item.ErrorMessage = ex.Message;
                    Interlocked.Increment(ref failed);
                    lock (conversionErrors)
                    {
                        conversionErrors.Add($"{item.Name}: {ex.Message}");
                    }
                }
                finally
                {
                    Application.Current.Dispatcher.Invoke(() => ProgressValue++);
                }
            });
        }
        catch (OperationCanceledException)
        {
            StatusText = $"Konvertierung abgebrochen. ({success} fertig, {skipped} übersprungen, {failed} fehlgeschlagen)";
        }
        finally
        {
            _actionCts?.Dispose();
            _actionCts = null;
            IsBusy = false;
        }

        if (!token.IsCancellationRequested)
        {
            StatusText = $"Fertig: {success} erfolgreich, {skipped} übersprungen, {failed} fehlgeschlagen.";
            if (failed == 0)
            {
                MessageBox.Show(
                    $"Alle {success} Datei(en) wurden erfolgreich konvertiert!{(skipped > 0 ? $" ({skipped} übersprungen)" : "")}",
                    "Konvertierung abgeschlossen",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        if (conversionErrors.Count > 0)
        {
            var summary = string.Join("\n", conversionErrors.Take(20));
            MessageBox.Show($"Fehler während der Konvertierung:\n\n{summary}", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private string? DetermineTargetFilePath(
        EmailFileItem item,
        TargetFormat targetFormat,
        string commonRoot,
        OverwriteStrategy overwriteStrategy,
        HashSet<string> plannedTargets,
        IReadOnlyList<EmailFileItem> filesToProcess)
    {
        string newExtension = item.Extension == ".msg" ? ".eml" : ".msg";

        string targetDirectory;
        if (CustomOutputDirectoryEnabled && !string.IsNullOrWhiteSpace(CustomOutputDirectory))
        {
            if (PreserveSubfolderStructure && !string.IsNullOrEmpty(commonRoot) && item.DirectoryName.StartsWith(commonRoot, StringComparison.OrdinalIgnoreCase))
            {
                var rel = Path.GetRelativePath(commonRoot, item.DirectoryName);
                targetDirectory = Path.Combine(CustomOutputDirectory, rel);
            }
            else
            {
                targetDirectory = CustomOutputDirectory;
            }
        }
        else
        {
            targetDirectory = item.DirectoryName;
        }

        string baseFileName = Path.GetFileNameWithoutExtension(item.FullPath) + newExtension;
        string targetFullPath = Path.Combine(targetDirectory, baseFileName);

        // Prüfen, ob die Zieldatei selbst Teil der aktuellen Eingabeliste ist (z.B. A.msg <-> A.eml im selben Ordner)
        bool isInSourceQueue = filesToProcess.Any(f => !ReferenceEquals(f, item) && f.FullPath.Equals(targetFullPath, StringComparison.OrdinalIgnoreCase));
        bool existsOnDisk = File.Exists(targetFullPath);
        bool alreadyPlanned = plannedTargets.Contains(targetFullPath);

        if (existsOnDisk || alreadyPlanned || isInSourceQueue)
        {
            if (overwriteStrategy == OverwriteStrategy.Skip)
            {
                return null;
            }
            // Wenn die Datei bereits geplant ist ODER ein anderes Quell-Element in der Warteschlange darstellt,
            // MUSS umbenannt werden, damit ein noch zu konvertierendes File nicht vorzeitig überschrieben oder gesperrt wird!
            else if (overwriteStrategy == OverwriteStrategy.Rename || alreadyPlanned || isInSourceQueue)
            {
                int counter = 1;
                var rawName = Path.GetFileNameWithoutExtension(item.FullPath);
                while (File.Exists(targetFullPath) || plannedTargets.Contains(targetFullPath) || filesToProcess.Any(f => f.FullPath.Equals(targetFullPath, StringComparison.OrdinalIgnoreCase)))
                {
                    targetFullPath = Path.Combine(targetDirectory, $"{rawName} ({counter}){newExtension}");
                    counter++;
                }
            }
        }

        return targetFullPath;
    }

    private static string GetCommonRootPath(IEnumerable<string> paths)
    {
        var pathList = paths.Distinct().ToList();
        if (pathList.Count == 0) return string.Empty;
        if (pathList.Count == 1) return pathList[0];

        string common = pathList[0];
        foreach (var p in pathList.Skip(1))
        {
            while (!p.StartsWith(common, StringComparison.OrdinalIgnoreCase) && common.Length > 0)
            {
                var parent = Directory.GetParent(common)?.FullName;
                if (parent == null || parent == common) { common = string.Empty; break; }
                common = parent;
            }
        }
        return common;
    }

    private void ExportReport()
    {
        if (Files.Count == 0) return;

        var saveDialog = new SaveFileDialog
        {
            Title = "Konvertierungsbericht exportieren",
            Filter = "CSV Datei (*.csv)|*.csv|Textdatei (*.txt)|*.txt",
            FileName = $"mailMorph_Bericht_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (saveDialog.ShowDialog() == true)
        {
            try
            {
                var sb = new StringBuilder();
                if (saveDialog.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                {
                    sb.AppendLine("Dateiname;Quelle;Status;Zielpfad;Fehlergrund");
                    foreach (var item in Files)
                    {
                        static string SanitizeCsv(string? val)
                        {
                            if (string.IsNullOrEmpty(val)) return string.Empty;
                            // Schutz gegen CSV/Excel Formula Injection (DDE-Angriffe)
                            char first = val[0];
                            if (first is '=' or '+' or '-' or '@' or '\t' or '\r')
                            {
                                val = "'" + val;
                            }
                            return val.Replace("\"", "\"\"");
                        }

                        sb.AppendLine($"\"{SanitizeCsv(item.Name)}\";\"{SanitizeCsv(item.FullPath)}\";\"{SanitizeCsv(item.StatusText)}\";\"{SanitizeCsv(item.OutputPath)}\";\"{SanitizeCsv(item.ErrorMessage)}\"");
                    }
                }
                else
                {
                    sb.AppendLine($"mailMorph Konvertierungsbericht - {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
                    sb.AppendLine(new string('=', 60));
                    foreach (var item in Files)
                    {
                        sb.AppendLine($"Datei:  {item.Name}");
                        sb.AppendLine($"Pfad:   {item.FullPath}");
                        sb.AppendLine($"Status: {item.StatusText}");
                        if (!string.IsNullOrEmpty(item.OutputPath))
                            sb.AppendLine($"Ziel:   {item.OutputPath}");
                        if (!string.IsNullOrEmpty(item.ErrorMessage))
                            sb.AppendLine($"Fehler: {item.ErrorMessage}");
                        sb.AppendLine(new string('-', 40));
                    }
                }

                File.WriteAllText(saveDialog.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("Bericht erfolgreich gespeichert!", "Exportiert", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Fehler beim Exportieren des Berichts: {ex.Message}", "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private static string GetApplicationVersion()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var infoVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrEmpty(infoVersion))
        {
            return infoVersion.Split('+')[0];
        }

        return assembly.GetName().Version?.ToString(3) ?? "1.0.0";
    }
}
