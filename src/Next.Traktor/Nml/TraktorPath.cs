namespace Next.Traktor.Nml;

/// <summary>
/// Builds track paths from Traktor locations in the same (Windows) form that is stored in the next database,
/// e.g. <c>M:\music\releases\x\01.flac</c>. Traktor separates directories with <c>/:</c>.
/// </summary>
public static class TraktorPath
{
    private const string TraktorSeparator = "/:";

    /// <summary>From a <c>LOCATION</c> element: <c>VOLUME="M:" DIR="/:music/:x/:" FILE="01.flac"</c>.</summary>
    public static string FromLocation(string? volume, string? dir, string? file) =>
        string.Concat(volume ?? "", (dir ?? "").Replace(TraktorSeparator, "\\"), file ?? "");

    /// <summary>From a playlist <c>PRIMARYKEY</c>: <c>KEY="M:/:music/:x/:01.flac"</c>.</summary>
    public static string FromPrimaryKey(string primaryKey) => primaryKey.Replace(TraktorSeparator, "\\");
}
