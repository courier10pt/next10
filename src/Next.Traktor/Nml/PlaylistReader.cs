using System.Xml.Linq;
using Next.Store.Playlists;
using Next.Tracks;

namespace Next.Traktor.Nml;

/// <summary>Reads the playlists (<c>PLAYLISTS</c> section) of a Traktor NML file.</summary>
public static class PlaylistReader
{
    public static readonly IReadOnlySet<string> PlaylistsToIgnore = new HashSet<string> { "_LOOPS", "_RECORDINGS" };

    /// <param name="lookup">Resolves a track path to a track in the collection, if present.</param>
    public static IReadOnlyList<Playlist> Read(string nmlPath, Func<string, TrackFile?>? lookup = null)
    {
        var root = ReadPlaylistsElement(nmlPath);
        if (root is null)
            return [];

        return root.Descendants("NODE")
            .Where(node => (string?)node.Attribute("TYPE") == "PLAYLIST")
            .Select(node => FromNode(node, lookup))
            .Where(playlist => !PlaylistsToIgnore.Contains(playlist.Title))
            .ToList();
    }

    internal static XElement? ReadPlaylistsElement(string nmlPath)
    {
        CollectionReader.ValidatePath(nmlPath);
        using var reader = CollectionReader.CreateReader(nmlPath);
        return reader.ReadToFollowing("PLAYLISTS") ? (XElement)XNode.ReadFrom(reader) : null;
    }

    /// <param name="node">A <c>NODE TYPE="PLAYLIST"</c> element.</param>
    internal static Playlist FromNode(XElement node, Func<string, TrackFile?>? lookup)
    {
        var title = (string?)node.Attribute("NAME") ?? "";
        var items = node.Element("PLAYLIST")?.Elements("ENTRY").Select(e => ToItem(e, lookup)).OfType<PlaylistItem>().ToList() ?? [];
        return new Playlist(title, GetPath(node, title), items);
    }

    internal static PlaylistItem? ToItem(XElement entry, Func<string, TrackFile?>? lookup)
    {
        var key = (string?)entry.Element("PRIMARYKEY")?.Attribute("KEY");
        if (string.IsNullOrEmpty(key))
            return null;
        var path = TraktorPath.FromPrimaryKey(key);
        return new PlaylistItem(key, path, lookup?.Invoke(path));
    }

    /// <summary>Folder names (excluding <c>$ROOT</c>) and the title, joined by '/'.</summary>
    private static string GetPath(XElement playlistNode, string title)
    {
        var parts = playlistNode.Ancestors("NODE")
            .Where(n => (string?)n.Attribute("TYPE") == "FOLDER" && (string?)n.Attribute("NAME") != "$ROOT")
            .Select(n => (string?)n.Attribute("NAME") ?? "")
            .Reverse()
            .Append(title);
        return string.Join("/", parts);
    }
}
