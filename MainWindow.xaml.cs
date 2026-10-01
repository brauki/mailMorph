using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using mailMorph.ViewModels;

namespace mailMorph;

public partial class MainWindow : Window
{
    private MainViewModel? ViewModel => DataContext as MainViewModel;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void VersionBadge_Click(object sender, RoutedEventArgs e)
    {
        var changelogWin = new Views.ChangelogWindow
        {
            Owner = this
        };
        changelogWin.ShowDialog();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void FileDropZone_MouseDown(object sender, MouseButtonEventArgs e)
    {
        SelectFiles();
    }

    private void SelectFiles_Click(object sender, RoutedEventArgs e)
    {
        SelectFiles();
    }

    private void SelectFiles()
    {
        var targetFormat = ViewModel != null ? (Models.TargetFormat)ViewModel.SelectedTargetFormatIndex : Models.TargetFormat.EmlOnly;
        string filter = targetFormat switch
        {
            Models.TargetFormat.MsgOnly => "EML Dateien (*.eml)|*.eml|Alle Dateien (*.*)|*.*",
            _ => "Outlook MSG Dateien (*.msg)|*.msg|Alle Dateien (*.*)|*.*"
        };

        var openFileDialog = new OpenFileDialog
        {
            Multiselect = true,
            Filter = filter
        };

        if (openFileDialog.ShowDialog() == true)
        {
            ViewModel?.AddFiles(openFileDialog.FileNames);
        }
    }

    private async void SelectFolder_Click(object sender, RoutedEventArgs e)
    {
        var folderDialog = new OpenFolderDialog
        {
            Title = "Ordner oder Laufwerk für rekursive Suche auswählen",
            Multiselect = false
        };

        if (folderDialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(folderDialog.FolderName))
        {
            if (ViewModel != null)
            {
                await ViewModel.AddFolderAsync(folderDialog.FolderName);
            }
        }
    }

    private async void FileDropZone_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && ViewModel != null)
            {
                foreach (var path in paths)
                {
                    if (Directory.Exists(path))
                    {
                        await ViewModel.AddFolderAsync(path);
                    }
                    else if (File.Exists(path))
                    {
                        ViewModel.AddFiles([path]);
                    }
                }
            }
        }
    }
}
