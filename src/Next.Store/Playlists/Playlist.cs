using Next.Tracks;

namespace Next.Store.Playlists;

public sealed record PlaylistItem(string TraktorPrimaryKey, string Path, TrackFile? TrackFile)
{
    public bool IsInCollection => TrackFile is not null;
}

/// <param name="Path">Folder path plus title, e.g. <c>sets/2023/warmup</c>.</param>
public sealed class Playlist(string title, string path, IReadOnlyList<PlaylistItem> items)
{
    public string Title { get; } = title;
    public string Path { get; } = path;
    public IReadOnlyList<PlaylistItem> Items { get; } = items;

    public override string ToString() => Path;
}
