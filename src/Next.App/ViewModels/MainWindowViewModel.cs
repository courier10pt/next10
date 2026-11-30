using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Next.App.Services;
using Next.Tracks;

namespace Next.App.ViewModels;

public partial class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly SettingsStore settingsStore;
    private readonly IFilePicker filePicker;
    private AppSettings settings;
    private LibrarySession? library;

    public MainWindowViewModel(SettingsStore settingsStore, IFilePicker filePicker)
    {
        this.settingsStore = settingsStore;
        this.filePicker = filePicker;
        settings = settingsStore.Load();
        Search = new SearchViewModel(() => library, ShowTrack);
        CurrentPage = Search;
    }

    public SearchViewModel Search { get; }

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; }

    /// <summary>Opens the library, or the settings first when the application has not been configured yet.</summary>
    public async Task StartAsync()
    {
        if (!settingsStore.Exists)
        {
            ShowSettings(isFirstRun: true);
            return;
        }
        await OpenLibraryAsync();
    }

    [RelayCommand]
    private void ShowSearch() => CurrentPage = Search;

    [RelayCommand]
    private void OpenSettings() => ShowSettings(isFirstRun: false);

    private void ShowSettings(bool isFirstRun) => CurrentPage = new SettingsViewModel(
        settings.Clone(),
        filePicker,
        settingsStore.FilePath,
        library?.DatabasePath,
        library?.Data.TrackFiles.FirstOrDefault()?.Path,
        isFirstRun,
        onSave: newSettings => _ = ApplySettingsAsync(newSettings, isFirstRun),
        onCancel: ShowSearch);

    private void ShowTrack(TrackFile track)
    {
        if (library is not null)
            CurrentPage = new TrackDetailsViewModel(track, library, ShowSearch, ShowTrack);
    }

    private async Task ApplySettingsAsync(AppSettings newSettings, bool isFirstRun)
    {
        var old = settings;
        settings = newSettings;
        settingsStore.Save(newSettings);
        CurrentPage = Search;

        var reopen = isFirstRun || library is null
            || old.DataFolder != newSettings.DataFolder
            || old.LegacyDatabasePath != newSettings.LegacyDatabasePath;

        if (reopen)
        {
            await OpenLibraryAsync();
            return;
        }

        var current = library!;
        current.UpdatePathMappings(newSettings.PathMappings);
        if (old.CollectionNmlPath != newSettings.CollectionNmlPath || old.EffectiveHistoryFolder != newSettings.EffectiveHistoryFolder)
        {
            current.Settings.CollectionNmlPath = newSettings.CollectionNmlPath;
            current.Settings.HistoryFolder = newSettings.HistoryFolder;
            await current.LoadTraktorExtrasAsync(new Progress<string>(m => Search.Status = m));
        }
        Search.Refresh();
    }

    private async Task OpenLibraryAsync()
    {
        var previous = library;
        library = null;
        previous?.Dispose();

        Search.BeginLoading();
        try
        {
            library = await LibrarySession.OpenAsync(settings.Clone(), new Progress<string>(Search.ReportLoading));
            Search.EndLoading(error: null);
        }
        catch (Exception ex)
        {
            Search.EndLoading(ex.Message);
        }
    }

    public void Dispose() => library?.Dispose();
}
