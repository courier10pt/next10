using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Next.App.Services;
using Next.Traktor.Import;
using Next.Tracks;

namespace Next.App.ViewModels;

/// <summary>Startup screen: shows loading progress, then searching the collection.</summary>
public partial class SearchViewModel(Func<LibrarySession?> getLibrary, Action<TrackFile> openTrack) : ViewModelBase
{
    public const int ResultLimit = 500;
    private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(250);

    private CancellationTokenSource? pendingSearch;

    public ObservableCollection<string> LoadLog { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReady))]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReady), nameof(HasLoadError))]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    public partial string? LoadError { get; set; }

    public bool HasLoadError => LoadError is not null;

    public bool IsReady => !IsLoading && LoadError is null && getLibrary() is not null;

    [ObservableProperty]
    public partial string Query { get; set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<TrackRowViewModel> Results { get; set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenSelectedCommand))]
    public partial TrackRowViewModel? SelectedTrack { get; set; }

    [ObservableProperty]
    public partial string ResultSummary { get; set; } = "";

    [ObservableProperty]
    public partial string Status { get; set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    public partial bool IsImporting { get; set; }

    [ObservableProperty]
    public partial double ImportProgress { get; set; }

    [ObservableProperty]
    public partial double ImportMaximum { get; set; } = 1;

    public void BeginLoading()
    {
        LoadLog.Clear();
        LoadError = null;
        Results = [];
        ResultSummary = "";
        IsLoading = true;
    }

    public void ReportLoading(string message) => LoadLog.Add(message);

    public void EndLoading(string? error)
    {
        IsLoading = false;
        LoadError = error;
        OnPropertyChanged(nameof(IsReady));
        ImportCommand.NotifyCanExecuteChanged();
        if (error is null)
        {
            var library = getLibrary();
            Status = library is null ? "" : $"{library.Data.TrackFiles.Count} tracks in {library.DatabasePath}";
            Refresh();
        }
    }

    /// <summary>Runs the current query again (e.g. after an import or a settings change).</summary>
    public void Refresh()
    {
        var library = getLibrary();
        if (library is null)
            return;

        var tracks = library.Data.Search(Query, ResultLimit);
        Results = tracks.Select(t => new TrackRowViewModel(t, library.PathResolver)).ToList();
        ResultSummary = string.IsNullOrWhiteSpace(Query)
            ? $"Latest {Results.Count} imports"
            : Results.Count >= ResultLimit ? $"First {ResultLimit} matches" : $"{Results.Count} matches";
    }

    partial void OnQueryChanged(string value) => _ = DebouncedRefreshAsync();

    private async Task DebouncedRefreshAsync()
    {
        pendingSearch?.Cancel();
        var cts = pendingSearch = new CancellationTokenSource();
        try
        {
            await Task.Delay(Debounce, cts.Token);
            Refresh();
        }
        catch (TaskCanceledException)
        {
        }
    }

    [RelayCommand]
    private void ClearQuery() => Query = "";

    private bool CanOpenSelected() => SelectedTrack is not null;

    [RelayCommand(CanExecute = nameof(CanOpenSelected))]
    private void OpenSelected()
    {
        if (SelectedTrack is not null)
            openTrack(SelectedTrack.Track);
    }

    private bool CanImport() => IsReady && !IsImporting;

    [RelayCommand(CanExecute = nameof(CanImport))]
    private async Task ImportAsync()
    {
        var library = getLibrary();
        var nml = library?.Settings.CollectionNmlPath;
        if (library is null)
            return;
        if (string.IsNullOrWhiteSpace(nml) || !File.Exists(nml))
        {
            Status = "Configure the location of Traktor's collection.nml in the settings first.";
            return;
        }

        IsImporting = true;
        ImportProgress = 0;
        try
        {
            var progress = new Progress<ImportProgress>(p =>
            {
                ImportMaximum = Math.Max(p.Total ?? p.Processed, 1);
                ImportProgress = p.Processed;
                Status = p.Message;
            });
            var report = await new CollectionImporter(library.Data).ImportAsync(nml, progress);
            Status = $"Import complete: {report}";
            Refresh();
        }
        catch (Exception ex)
        {
            Status = $"Import failed: {ex.Message}";
        }
        finally
        {
            IsImporting = false;
        }
    }
}
