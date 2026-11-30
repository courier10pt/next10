using System.Collections.Specialized;
using Next.Session.KeyIndex;
using Next.Store.TrackFiles;
using Next.Tonality;
using Next.Tracks;

namespace Next.Session;

/// <summary>
/// Key indexes over the track collection used for finding matches. The indexes are rebuilt lazily
/// after the collection changed.
/// </summary>
public sealed class SessionDataContext : IDisposable
{
    private readonly TrackFileCollection collection;
    private readonly Lock sync = new();
    private readonly DMFloatKeyIndex<TrackFile> n100Index = new(t => t.N100Key);
    private Dictionary<DMKey, List<TrackFile>> tracksPerKey = new();
    private bool dirty = true;

    public SessionDataContext(TrackFileCollection collection)
    {
        this.collection = collection ?? throw new ArgumentNullException(nameof(collection));
        collection.CollectionChanged += OnCollectionChanged;
    }

    public IEnumerable<TrackFile> GetN100Slice(DMFloatKey centre, CentimeOffset maxDeviation)
    {
        lock (sync)
        {
            EnsureIndexes();
            return n100Index.GetSlice(centre, maxDeviation).ToList();
        }
    }

    public IReadOnlyList<TrackFile> GetTracksWithKey(DMKey key)
    {
        lock (sync)
        {
            EnsureIndexes();
            return tracksPerKey.TryGetValue(key, out var tracks) ? tracks : [];
        }
    }

    public IReadOnlyList<TrackFile> AllTracks() => collection.Snapshot();

    public TrackFile? GetByPath(string path) => collection.GetByPath(path);

    private void EnsureIndexes()
    {
        if (!dirty) return;

        var tracks = collection.Snapshot();
        n100Index.Reset();
        foreach (var track in tracks)
            n100Index.Put(track);

        tracksPerKey = tracks
            .Where(t => t.Key is not null)
            .GroupBy(t => t.Key!)
            .ToDictionary(g => g.Key, g => g.ToList());

        dirty = false;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        lock (sync)
            dirty = true;
    }

    public void Dispose()
    {
        collection.CollectionChanged -= OnCollectionChanged;
        n100Index.Reset();
    }
}
