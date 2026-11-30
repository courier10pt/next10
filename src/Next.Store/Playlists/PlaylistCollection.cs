using System.Collections;

namespace Next.Store.Playlists;

/// <summary>Thread-safe set of playlists, keyed by playlist path. Enumeration works on a snapshot.</summary>
public sealed class PlaylistCollection : IReadOnlyCollection<Playlist>
{
    private readonly Lock sync = new();
    private SortedDictionary<string, Playlist> playlists = new(StringComparer.Ordinal);
    private Dictionary<string, SortedSet<string>> playlistPathsPerTrackPath = new(StringComparer.Ordinal);

    public int Count
    {
        get { lock (sync) return playlists.Count; }
    }

    public bool Contains(string playlistPath)
    {
        lock (sync) return playlists.ContainsKey(playlistPath);
    }

    public void Add(Playlist playlist)
    {
        lock (sync) AddTo(playlists, playlistPathsPerTrackPath, playlist);
    }

    /// <summary>Atomically replaces all playlists.</summary>
    public void ReplaceAll(IEnumerable<Playlist> newPlaylists)
    {
        var byPath = new SortedDictionary<string, Playlist>(StringComparer.Ordinal);
        var perTrack = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var playlist in newPlaylists)
            AddTo(byPath, perTrack, playlist);

        lock (sync)
        {
            playlists = byPath;
            playlistPathsPerTrackPath = perTrack;
        }
    }

    public bool Remove(Playlist playlist)
    {
        lock (sync)
        {
            if (!playlists.Remove(playlist.Path))
                return false;

            foreach (var item in playlist.Items)
            {
                if (playlistPathsPerTrackPath.TryGetValue(item.Path, out var paths))
                    paths.Remove(playlist.Path);
            }
            return true;
        }
    }

    public IReadOnlyList<Playlist> FindByTrackPath(string trackPath)
    {
        lock (sync)
        {
            return playlistPathsPerTrackPath.TryGetValue(trackPath, out var paths)
                ? paths.Select(p => playlists[p]).ToList()
                : [];
        }
    }

    public void Clear() => ReplaceAll([]);

    public IEnumerator<Playlist> GetEnumerator()
    {
        lock (sync) return playlists.Values.ToList().GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static void AddTo(
        SortedDictionary<string, Playlist> byPath, Dictionary<string, SortedSet<string>> perTrack, Playlist playlist)
    {
        if (!byPath.TryAdd(playlist.Path, playlist))
            return;

        foreach (var item in playlist.Items)
        {
            if (!perTrack.TryGetValue(item.Path, out var paths))
                perTrack[item.Path] = paths = new SortedSet<string>(StringComparer.Ordinal);
            paths.Add(playlist.Path);
        }
    }
}
