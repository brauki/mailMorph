using System.IO;
using mailMorph.ViewModels;

namespace mailMorph.Models;

public enum FileItemStatus
{
    Pending,
    Scanning,
    Simulating,
    SimulationSuccess,
    SimulationFailed,
    Converting,
    Success,
    Failed,
    Skipped
}

public class EmailFileItem : ViewModelBase
{
    private FileItemStatus _status = FileItemStatus.Pending;
    private string? _errorMessage;
    private string? _outputPath;

    public FileInfo FileInfo { get; }
    public string Name => FileInfo.Name;
    public string Extension => FileInfo.Extension.ToLowerInvariant();
    public string FullPath => FileInfo.FullName;
    public string DirectoryName => FileInfo.DirectoryName ?? string.Empty;

    public FileItemStatus Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusIcon));
                OnPropertyChanged(nameof(StatusColor));
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public string? OutputPath
    {
        get => _outputPath;
        set => SetProperty(ref _outputPath, value);
    }

    public string StatusIcon => Status switch
    {
        FileItemStatus.Pending => "\uE718",             // Clock / wait
        FileItemStatus.Simulating => "\uE721",          // Search / magnifying glass
        FileItemStatus.SimulationSuccess => "\uE73E",   // Checkmark
        FileItemStatus.SimulationFailed => "\uE783",    // Alert / error
        FileItemStatus.Converting => "\uE895",          // Sync / converting
        FileItemStatus.Success => "\uE8FB",             // Completed check
        FileItemStatus.Failed => "\uE711",              // X mark
        FileItemStatus.Skipped => "\uE7BA",             // Skip icon
        _ => "\uE718"
    };

    public string StatusColor => Status switch
    {
        FileItemStatus.Pending => "#777777",
        FileItemStatus.Simulating => "#00A2FF",
        FileItemStatus.SimulationSuccess => "#28A745",
        FileItemStatus.SimulationFailed => "#FF5555",
        FileItemStatus.Converting => "#EAA300",
        FileItemStatus.Success => "#2ECC71",
        FileItemStatus.Failed => "#E74C3C",
        FileItemStatus.Skipped => "#95A5A6",
        _ => "#777777"
    };

    public string StatusText => Status switch
    {
        FileItemStatus.Pending => "Bereit",
        FileItemStatus.Simulating => "Wird geprüft...",
        FileItemStatus.SimulationSuccess => "Prüfung OK",
        FileItemStatus.SimulationFailed => $"Fehler: {ErrorMessage}",
        FileItemStatus.Converting => "Konvertiere...",
        FileItemStatus.Success => "Erfolgreich konvertiert",
        FileItemStatus.Failed => $"Fehler: {ErrorMessage}",
        FileItemStatus.Skipped => "Übersprungen (existiert bereits)",
        _ => string.Empty
    };

    public EmailFileItem(FileInfo fileInfo)
    {
        FileInfo = fileInfo;
    }
}
