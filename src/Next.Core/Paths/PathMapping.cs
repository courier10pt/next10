namespace Next.Paths;

/// <summary>
/// Maps a prefix of an original (Traktor / Windows) track path to a local folder,
/// e.g. <c>M:</c> → <c>/mnt/ntfs</c> or <c>M:\music</c> → <c>/home/bob/Music</c>.
/// </summary>
public sealed record PathMapping(string From, string To);
