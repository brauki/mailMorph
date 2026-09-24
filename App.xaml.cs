using System.Windows;

namespace mailMorph;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += (s, e) =>
        {
            System.IO.File.WriteAllText("crash.log", e.Exception.ToString());
            MessageBox.Show(e.Exception.ToString(), "Startup Crash", MessageBoxButton.OK, MessageBoxImage.Error);
        };

        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                System.IO.File.WriteAllText("crash_domain.log", ex.ToString());
            }
        };

        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Length > 0 && MainWindow is MainWindow mainWin)
        {
            var vm = mainWin.DataContext as ViewModels.MainViewModel;
            if (vm != null)
            {
                foreach (var arg in e.Args)
                {
                    if (System.IO.Directory.Exists(arg))
                    {
                        await vm.AddFolderAsync(arg);
                    }
                    else if (System.IO.File.Exists(arg))
                    {
                        vm.AddFiles([arg]);
                    }
                }
            }
        }
    }
}
