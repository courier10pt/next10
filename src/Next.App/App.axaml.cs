using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Next.App.Services;
using Next.App.ViewModels;
using Next.App.Views;

namespace Next.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            var viewModel = new MainWindowViewModel(
                new SettingsStore(Program.SettingsFilePath ?? SettingsStore.DefaultFilePath),
                new StorageFilePicker(() => TopLevel.GetTopLevel(window)));
            window.DataContext = viewModel;
            desktop.MainWindow = window;
            desktop.ShutdownRequested += (_, _) => viewModel.Dispose();
            window.Opened += async (_, _) => await viewModel.StartAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
