using Next.Paths;
using Next.Store.Database;
using Next.Store.Playlists;
using Next.Store.TrackFiles;
using Next.Traktor.History;
using Next.Traktor.Nml;
using Next.Tracks;

namespace Next.App.Services;

/// <summary>A track played in a Traktor history session.</summary>
public sealed record HistoryPlay(DateTime PlayedAt, string SessionName, int? Deck);

/// <summary>The loaded library: database, search index, playlists and history, plus how to resolve file paths.</summary>
public sealed class LibrarySession : IDisposable
{
    private IReadOnlyDictionary<string, List<HistoryPlay>> historyPerPath = new Dictionary<string, List<HistoryPlay>>();

    private LibrarySession(AppSettings settings, TrackFileDataContext data, string databasePath, bool copiedFromLegacy)
    {
        Settings = settings;
        Data = data;
        DatabasePath = databasePath;
        CopiedFromLegacy = copiedFromLegacy;
        PathResolver = new PathMappingResolver(settings.PathMappings);
    }

    public AppSettings Settings { get; }
    public TrackFileDataContext Data { get; }
    public string DatabasePath { get; }
    public bool CopiedFromLegacy { get; }
    public IPathResolver PathResolver { get; private set; }

    public void UpdatePathMappings(IEnumerable<PathMapping> mappings) => PathResolver = new PathMappingResolver(mappings);

    public static async Task<LibrarySession> OpenAsync(AppSettings settings, IProgress<string> progress, CancellationToken cancellationToken = default)
    {
        var (databasePath, copied) = await Task.Run(() => DatabaseBootstrap.Prepare(settings.DataFolder, settings.LegacyDatabasePath), cancellationToken);
        if (copied)
            progress.Report($"Copied {settings.LegacyDatabasePath} to {databasePath}");

        var data = await TrackFileDataContext.LoadAsync(databasePath, progress, cancellationToken);
        var session = new LibrarySession(settings, data, databasePath, copied);
        await session.LoadTraktorExtrasAsync(progress);
        return session;
    }

    /// <summary>Reads playlists from collection.nml and plays from the history folder. Failures are reported, not thrown.</summary>
    public async Task LoadTraktorExtrasAsync(IProgress<string> progress)
    {
        var nml = Settings.CollectionNmlPath;
        if (!string.IsNullOrWhiteSpace(nml) && File.Exists(nml))
        {
            try
            {
                progress.Report("Reading Traktor playlists");
                var playlists = await Task.Run(() => PlaylistReader.Read(nml, Data.TrackFiles.GetByPath));
                Data.Playlists.ReplaceAll(playlists);
                progress.Report($"{playlists.Count} playlists");
            }
            catch (Exception ex)
            {
                progress.Report($"Could not read playlists: {ex.Message}");
            }
        }

        var historyFolder = Settings.EffectiveHistoryFolder;
        if (!string.IsNullOrWhiteSpace(historyFolder) && Directory.Exists(historyFolder))
        {
            progress.Report("Reading Traktor history");
            var (plays, sessions, errors) = await Task.Run(() => ReadHistory(historyFolder));
            historyPerPath = plays;
            progress.Report($"{sessions} history sessions" + (errors > 0 ? $" ({errors} unreadable)" : ""));
        }
    }

    public IReadOnlyList<Playlist> PlaylistsContaining(TrackFile track) => Data.Playlists.FindByTrackPath(track.Path);

    public IReadOnlyList<HistoryPlay> HistoryOf(TrackFile track) =>
        historyPerPath.TryGetValue(track.Path, out var plays) ? plays : [];

    private static (Dictionary<string, List<HistoryPlay>> Plays, int Sessions, int Errors) ReadHistory(string folder)
    {
        var plays = new Dictionary<string, List<HistoryPlay>>(StringComparer.Ordinal);
        int sessions = 0, errors = 0;
        foreach (var file in HistoryReader.ListFiles(folder))
        {
            try
            {
                foreach (var item in HistoryReader.Read(file).Items)
                {
                    if (!plays.TryGetValue(item.Path, out var list))
                        plays[item.Path] = list = [];
                    list.Add(new HistoryPlay(item.StartedAt ?? file.StartedAt, file.Name, item.Deck));
                }
                sessions++;
            }
            catch (Exception)
            {
                errors++;
            }
        }
        foreach (var list in plays.Values)
            list.Sort((a, b) => b.PlayedAt.CompareTo(a.PlayedAt));
        return (plays, sessions, errors);
    }

    public void Dispose() => Data.Dispose();
}
