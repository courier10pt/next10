using System.Collections;
using System.Collections.Specialized;
using Next.Tracks;

namespace Next.Store.TrackFiles;

public enum UpsertOutcome { Added, Updated, Unchanged, Skipped }

public sealed record UpsertSummary(int Added, int Updated, int Unchanged, int Skipped)
{
    public int Total => Added + Updated + Unchanged + Skipped;
}

/// <summary>
/// In-memory collection of all track files, keyed by path and database id, persisting changes
/// through the stores. Thread-safe; enumeration works on a snapshot.
/// </summary>
public class TrackFileCollection : IReadOnlyCollection<TrackFile>, INotifyCollectionChanged
{
    private readonly Lock sync = new();
    private readonly ITrackFileStore trackFileStore;
    private readonly ITrackFileTagStore tagStore;
    private readonly Dictionary<string, TrackFile> perPath = new(StringComparer.Ordinal);
    private readonly Dictionary<int, TrackFile> perDatabaseId = new();

    public TrackFileCollection(ITrackFileStore trackFileStore, ITrackFileTagStore tagStore, FollowUpCollection followUps)
    {
        this.trackFileStore = trackFileStore;
        this.tagStore = tagStore;
        FollowUps = followUps;
    }

    public FollowUpCollection FollowUps { get; }

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    public int Count
    {
        get { lock (sync) return perPath.Count; }
    }

    /// <summary>Replaces the contents with tracks loaded from the database, without persisting.</summary>
    public void Load(IEnumerable<TrackFile> trackFiles)
    {
        lock (sync)
        {
            perPath.Clear();
            perDatabaseId.Clear();
            FollowUps.Clear();
            foreach (var trackFile in trackFiles)
            {
                perPath[trackFile.Path] = trackFile;
                perDatabaseId[trackFile.DatabaseId] = trackFile;
            }
        }
        Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>
    /// Adds a new track or takes over the metadata of <paramref name="incoming"/> into the existing track
    /// with the same path. Tracks without a key are skipped.
    /// </summary>
    public UpsertOutcome Upsert(TrackFile incoming) => UpsertBatch([incoming])[0];

    /// <summary>
    /// Upserts all <paramref name="trackFiles"/> in a single batch (one database transaction). When persisting fails,
    /// the collection is left unchanged.
    /// </summary>
    public UpsertSummary UpsertMany(IEnumerable<TrackFile> trackFiles)
    {
        var outcomes = UpsertBatch(trackFiles);
        return new UpsertSummary(
            outcomes.Count(o => o == UpsertOutcome.Added),
            outcomes.Count(o => o == UpsertOutcome.Updated),
            outcomes.Count(o => o == UpsertOutcome.Unchanged),
            outcomes.Count(o => o == UpsertOutcome.Skipped));
    }

    private List<UpsertOutcome> UpsertBatch(IEnumerable<TrackFile> trackFiles)
    {
        var outcomes = new List<UpsertOutcome>();
        var updates = new List<(TrackFile Existing, TrackFile Incoming)>();
        var inserts = new List<(TrackFile Incoming, int Id)>();
        var changes = new List<NotifyCollectionChangedEventArgs>();

        lock (sync)
        {
            // Phase 1: persist. In-memory state is only touched once the batch has been committed.
            var pendingPaths = new HashSet<string>(StringComparer.Ordinal);
            trackFileStore.InBatch(() =>
            {
                foreach (var incoming in trackFiles)
                {
                    if (incoming.Key is null || !pendingPaths.Add(incoming.Path))
                    {
                        outcomes.Add(UpsertOutcome.Skipped);
                    }
                    else if (perPath.TryGetValue(incoming.Path, out var existing))
                    {
                        if (!existing.MetadataDiffers(incoming))
                        {
                            outcomes.Add(UpsertOutcome.Unchanged);
                            continue;
                        }
                        trackFileStore.Update(existing.CopyWithMetadata(incoming));
                        updates.Add((existing, incoming));
                        outcomes.Add(UpsertOutcome.Updated);
                    }
                    else
                    {
                        inserts.Add((incoming, trackFileStore.Insert(incoming)));
                        outcomes.Add(UpsertOutcome.Added);
                    }
                }
            });

            // Phase 2: apply.
            foreach (var (existing, incoming) in updates)
            {
                existing.UpdateMetadata(incoming);
                changes.Add(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, existing, existing));
            }
            foreach (var (incoming, id) in inserts)
            {
                incoming.DatabaseId = id;
                perPath[incoming.Path] = incoming;
                perDatabaseId[id] = incoming;
                changes.Add(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, incoming));
            }
        }

        foreach (var change in changes)
            Raise(change);

        return outcomes;
    }

    public bool Remove(TrackFile trackFile)
    {
        TrackFile? existing;
        lock (sync)
        {
            if (!perPath.TryGetValue(trackFile.Path, out existing))
                return false;

            trackFileStore.Delete(existing);
            perPath.Remove(existing.Path);
            perDatabaseId.Remove(existing.DatabaseId);
        }

        Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, existing));
        return true;
    }

    public TrackFile? GetByPath(string path)
    {
        lock (sync) return perPath.GetValueOrDefault(path);
    }

    public TrackFile? GetByDatabaseId(int id)
    {
        lock (sync) return perDatabaseId.GetValueOrDefault(id);
    }

    /// <summary>Tags a track. For exclusive categories, other tags of the same category are removed.</summary>
    public void AddTag(TrackFile trackFile, Tag tag)
    {
        lock (sync)
        {
            if (tag.Category.IsExclusive)
            {
                foreach (var other in trackFile.Tags.Where(t => t.Category.Equals(tag.Category) && !t.Equals(tag)).ToList())
                {
                    tagStore.RemoveTrackFileTag(trackFile, other);
                    trackFile.RemoveTag(other);
                }
            }

            if (trackFile.HasTag(tag))
                return;

            tagStore.AddTrackFileTag(trackFile, tag);
            trackFile.AddTag(tag);
        }
        Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, trackFile, trackFile));
    }

    public void RemoveTag(TrackFile trackFile, Tag tag)
    {
        lock (sync)
        {
            if (!trackFile.HasTag(tag))
                return;

            tagStore.RemoveTrackFileTag(trackFile, tag);
            trackFile.RemoveTag(tag);
        }
        Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, trackFile, trackFile));
    }

    public IReadOnlyList<TrackFile> Snapshot()
    {
        lock (sync) return perPath.Values.ToList();
    }

    /// <summary>Most recently imported tracks, ordered by release and track number within an import date.</summary>
    public IReadOnlyList<TrackFile> NewestImports(int limit) => Snapshot()
        .OrderByDescending(tf => tf.ImportDate)
        .ThenBy(tf => tf.ReleaseTitle, StringComparer.OrdinalIgnoreCase)
        .ThenBy(tf => int.TryParse(tf.ReleaseTrackId, out var n) ? n : int.MaxValue)
        .ThenBy(tf => tf.ReleaseTrackId, StringComparer.Ordinal)
        .Take(limit)
        .ToList();

    public IEnumerator<TrackFile> GetEnumerator() => Snapshot().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private void Raise(NotifyCollectionChangedEventArgs args) => CollectionChanged?.Invoke(this, args);
}
