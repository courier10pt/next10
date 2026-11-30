namespace Next.Tracks;

/// <summary>
/// Helpers for track paths. Track paths are identities as written by Traktor on Windows
/// (e.g. <c>M:\music\releases\a.flac</c>) and are handled independently of the host OS.
/// </summary>
public static class TrackPath
{
    private static readonly char[] Separators = ['\\', '/'];

    public static string GetFileName(string path)
    {
        var index = path.LastIndexOfAny(Separators);
        return index < 0 ? path : path[(index + 1)..];
    }

    /// <summary>Extension including the leading dot, or empty.</summary>
    public static string GetExtension(string path)
    {
        var fileName = GetFileName(path);
        var index = fileName.LastIndexOf('.');
        return index <= 0 ? string.Empty : fileName[index..];
    }

    public static string GetDirectory(string path)
    {
        var index = path.LastIndexOfAny(Separators);
        return index < 0 ? string.Empty : path[..index];
    }

    public static FileTypes GetFileType(string path)
    {
        var extension = GetExtension(path).TrimStart('.');
        return Enum.TryParse(extension, ignoreCase: true, out FileTypes fileType) ? fileType : FileTypes.Other;
    }

    /// <summary>True if <paramref name="segment"/> is one of the directory names in <paramref name="path"/>.</summary>
    public static bool HasDirectorySegment(string path, string segment) =>
        GetDirectory(path).Split(Separators).Contains(segment, StringComparer.Ordinal);
}
