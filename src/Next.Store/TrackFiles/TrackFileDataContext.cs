using Next.Store.Database;
using Next.Store.Playlists;
using Next.Store.Search;
using Next.Tracks;

namespace Next.Store.TrackFiles;

/// <summary>Everything loaded from the next database, plus the search index over it.</summary>
public sealed class TrackFileDataContext : IDisposable
{
    private TrackFileDataContext(DbStores stores, TrackFileCollection trackFiles, TagCollection tags, TrackSearchIndex searchIndex)
    {
        Stores = stores;
        TrackFiles = trackFiles;
        Tags = tags;
        SearchIndex = searchIndex;
    }

    public DbStores Stores { get; }
    public TrackFileCollection TrackFiles { get; }
    public TagCollection Tags { get; }
    public TrackSearchIndex SearchIndex { get; }
    public PlaylistCollection Playlists { get; } = new();

    public static Task<TrackFileDataContext> LoadAsync(string databasePath, IProgress<string>? progress = null, CancellationToken cancellationToken = default) =>
        Task.Run(() => Load(databasePath, progress, cancellationToken), cancellationToken);

    public static TrackFileDataContext Load(string databasePath, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        progress?.Report($"Opening database {databasePath}");
        var db = Db.Open(databasePath);
        try
        {
            var stores = new DbStores(db);

            progress?.Report("Loading tag categories");
            var tags = new TagCollection(stores.Tags.GetAllCategoriesWithValues().Select(dto => dto.ToTagCategory()), stores);
            cancellationToken.ThrowIfCancellationRequested();

            progress?.Report("Loading tracks");
            var followUps = new FollowUpCollection(stores);
            var trackFiles = new TrackFileCollection(stores, stores, followUps);
            trackFiles.Load(stores.TrackFiles.GetAll().Select(dto => dto.ToTrackFile()));
            progress?.Report($"{trackFiles.Count} tracks loaded");
            cancellationToken.ThrowIfCancellationRequested();

            progress?.Report("Loading track tags");
            foreach (var dto in stores.TrackFileTags.GetAll())
            {
                var track = trackFiles.GetByDatabaseId((int)dto.trackfile_id);
                var tag = tags.GetById((int)dto.tag_value_id);
                if (track is not null && tag is not null)
                    track.AddTag(tag);
            }

            progress?.Report("Loading follow-ups");
            foreach (var dto in stores.FollowUps.GetAll())
            {
                var from = trackFiles.GetByDatabaseId((int)dto.from_id);
                var to = trackFiles.GetByDatabaseId((int)dto.to_id);
                if (from is not null && to is not null && !from.Equals(to))
                    followUps.Add(new FollowUp(from, to, dto.Rating, dto.remark), seed: true);
            }
            progress?.Report($"{followUps.Count} follow-ups loaded");
            cancellationToken.ThrowIfCancellationRequested();

            progress?.Report("Building search index");
            var searchIndex = new TrackSearchIndex();
            searchIndex.Attach(trackFiles);
            progress?.Report("Ready");

            return new TrackFileDataContext(stores, trackFiles, tags, searchIndex);
        }
        catch
        {
            db.Dispose();
            throw;
        }
    }

    /// <summary>Tracks matching <paramref name="query"/>; the newest imports when the query is empty.</summary>
    public IReadOnlyList<TrackFile> Search(string? query, int limit = 200)
    {
        if (FtsQuery.Build(query) is null)
            return TrackFiles.NewestImports(limit);

        return SearchIndex.Search(query, limit)
            .Select(TrackFiles.GetByDatabaseId)
            .OfType<TrackFile>()
            .ToList();
    }

    public void Dispose()
    {
        SearchIndex.Dispose();
        Stores.Db.Dispose();
    }
}
