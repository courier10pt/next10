using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Next.App.Services;
using Next.Paths;
using Next.Store.Database;
using Next.Traktor.History;

namespace Next.App.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly IFilePicker filePicker;
    private readonly Action<AppSettings> onSave;
    private readonly Action onCancel;
    private readonly string? samplePath;

    public SettingsViewModel(
        AppSettings settings,
        IFilePicker filePicker,
        string settingsFilePath,
        string? currentDatabasePath,
        string? samplePath,
        bool isFirstRun,
        Action<AppSettings> onSave,
        Action onCancel)
    {
        this.filePicker = filePicker;
        this.onSave = onSave;
        this.onCancel = onCancel;
        this.samplePath = samplePath;
        SettingsFilePath = settingsFilePath;
        CurrentDatabasePath = currentDatabasePath;
        IsFirstRun = isFirstRun;

        DataFolder = settings.DataFolder;
        LegacyDatabasePath = settings.LegacyDatabasePath ?? "";
        CollectionNmlPath = settings.CollectionNmlPath ?? "";
        HistoryFolder = settings.HistoryFolder ?? "";
        foreach (var mapping in settings.PathMappings)
            AddMappingRow(mapping.From, mapping.To);
    }

    public bool IsFirstRun { get; }
    public bool CanCancel => !IsFirstRun;
    public string SettingsFilePath { get; }
    public string? CurrentDatabasePath { get; }
    public string SaveText => IsFirstRun ? "Save and open library" : "Save";

    public ObservableCollection<PathMappingRowViewModel> PathMappings { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DataFolderInfo))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string DataFolder { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LegacyDatabaseInfo), nameof(DataFolderInfo))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string LegacyDatabasePath { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CollectionInfo), nameof(HistoryInfo), nameof(HistoryPlaceholder))]
    public partial string CollectionNmlPath { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HistoryInfo))]
    public partial string HistoryFolder { get; set; } = "";

    public string DataFolderInfo
    {
        get
        {
            if (string.IsNullOrWhiteSpace(DataFolder))
                return "⚠ Required";
            var database = Path.Combine(DataFolder, Db.DefaultFileName);
            if (DatabaseBootstrap.IsSameFile(database, LegacyDatabasePath))
                return "⚠ This folder contains the legacy database, which must stay untouched. Choose another folder.";
            if (File.Exists(database))
                return $"✔ Uses {database}";
            return File.Exists(LegacyDatabasePath)
                ? $"The legacy database will be copied to {database}"
                : $"A new, empty database will be created at {database}";
        }
    }

    public string LegacyDatabaseInfo =>
        string.IsNullOrWhiteSpace(LegacyDatabasePath) ? "Optional"
        : File.Exists(LegacyDatabasePath) ? "✔ Found. Only copied when the data folder has no database yet; never modified."
        : "⚠ File not found";

    public string CollectionInfo =>
        string.IsNullOrWhiteSpace(CollectionNmlPath) ? "Needed to import tracks and read playlists"
        : File.Exists(CollectionNmlPath) ? "✔ Found"
        : "⚠ File not found";

    public string HistoryPlaceholder =>
        string.IsNullOrWhiteSpace(CollectionNmlPath) ? "History folder" : $"Default: {EffectiveHistoryFolder}";

    private string? EffectiveHistoryFolder => ToSettings().EffectiveHistoryFolder;

    public string HistoryInfo
    {
        get
        {
            var folder = EffectiveHistoryFolder;
            if (string.IsNullOrWhiteSpace(folder)) return "Optional";
            if (!Directory.Exists(folder)) return "⚠ Folder not found";
            return $"✔ {HistoryReader.ListFiles(folder).Count} history files";
        }
    }

    public string MappingPreview
    {
        get
        {
            if (samplePath is null)
                return "";
            var resolved = new PathMappingResolver(CurrentMappings()).Resolve(samplePath);
            return $"Example: {samplePath} → {resolved} {(File.Exists(resolved) ? "✔ found" : "⚠ not found")}";
        }
    }

    private IEnumerable<PathMapping> CurrentMappings() =>
        PathMappings.Where(m => !string.IsNullOrWhiteSpace(m.From)).Select(m => new PathMapping(m.From.Trim(), m.To.Trim()));

    public AppSettings ToSettings() => new()
    {
        DataFolder = DataFolder.Trim(),
        LegacyDatabasePath = NullIfBlank(LegacyDatabasePath),
        CollectionNmlPath = NullIfBlank(CollectionNmlPath),
        HistoryFolder = NullIfBlank(HistoryFolder),
        PathMappings = CurrentMappings().ToList(),
    };

    private static string? NullIfBlank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [RelayCommand]
    private async Task BrowseDataFolderAsync()
    {
        if (await filePicker.PickFolderAsync("Data folder", DataFolder) is { } path)
            DataFolder = path;
    }

    [RelayCommand]
    private async Task BrowseLegacyDatabaseAsync()
    {
        if (await filePicker.PickFileAsync("Database of the original next application", LegacyDatabasePath, "*.sqlite") is { } path)
            LegacyDatabasePath = path;
    }

    [RelayCommand]
    private async Task BrowseCollectionAsync()
    {
        if (await filePicker.PickFileAsync("Traktor collection", CollectionNmlPath, "*.nml") is { } path)
            CollectionNmlPath = path;
    }

    [RelayCommand]
    private async Task BrowseHistoryFolderAsync()
    {
        if (await filePicker.PickFolderAsync("Traktor history folder", HistoryFolder.Length > 0 ? HistoryFolder : EffectiveHistoryFolder) is { } path)
            HistoryFolder = path;
    }

    [RelayCommand]
    private void AddMapping() => AddMappingRow(PathMappings.Count == 0 ? "M:" : "", "");

    private void AddMappingRow(string from, string to)
    {
        var row = new PathMappingRowViewModel(from, to, filePicker, RemoveMapping);
        row.PropertyChanged += (_, _) => OnPropertyChanged(nameof(MappingPreview));
        PathMappings.Add(row);
        OnPropertyChanged(nameof(MappingPreview));
    }

    private void RemoveMapping(PathMappingRowViewModel row)
    {
        PathMappings.Remove(row);
        OnPropertyChanged(nameof(MappingPreview));
    }

    private bool CanSave() =>
        !string.IsNullOrWhiteSpace(DataFolder)
        && !DatabaseBootstrap.IsSameFile(Path.Combine(DataFolder, Db.DefaultFileName), LegacyDatabasePath);

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        if (CanSave())
            onSave(ToSettings());
    }

    [RelayCommand]
    private void Cancel() => onCancel();
}

public partial class PathMappingRowViewModel(string from, string to, IFilePicker filePicker, Action<PathMappingRowViewModel> remove)
    : ObservableObject
{
    [ObservableProperty]
    public partial string From { get; set; } = from;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToInfo))]
    public partial string To { get; set; } = to;

    public string ToInfo => string.IsNullOrWhiteSpace(To) ? "" : Directory.Exists(To) ? "✔" : "⚠ not found";

    [RelayCommand]
    private async Task BrowseAsync()
    {
        if (await filePicker.PickFolderAsync("Local folder", To) is { } path)
            To = path;
    }

    [RelayCommand]
    private void Remove() => remove(this);
}
