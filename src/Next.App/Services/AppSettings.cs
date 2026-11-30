using System.Text.Json.Serialization;
using Next.Paths;

namespace Next.App.Services;

public sealed class AppSettings
{
    /// <summary>Folder containing the next database (<c>nextdb.sqlite</c>).</summary>
    public string DataFolder { get; set; } = DefaultDataFolder;

    /// <summary>
    /// Database of the original next application. It is copied into <see cref="DataFolder"/> when that
    /// does not contain a database yet; the original is never modified.
    /// </summary>
    public string? LegacyDatabasePath { get; set; }

    /// <summary>Traktor's <c>collection.nml</c>.</summary>
    public string? CollectionNmlPath { get; set; }

    /// <summary>Traktor's history folder; defaults to <c>History</c> next to the collection.</summary>
    public string? HistoryFolder { get; set; }

    /// <summary>Maps the (Windows) paths in the collection to local folders.</summary>
    public List<PathMapping> PathMappings { get; set; } = [];

    public static string DefaultDataFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "next10");

    [JsonIgnore]
    public string? EffectiveHistoryFolder =>
        !string.IsNullOrWhiteSpace(HistoryFolder)
            ? HistoryFolder
            : string.IsNullOrWhiteSpace(CollectionNmlPath)
                ? null
                : Path.Combine(Path.GetDirectoryName(CollectionNmlPath) ?? "", "History");

    public AppSettings Clone() => new()
    {
        DataFolder = DataFolder,
        LegacyDatabasePath = LegacyDatabasePath,
        CollectionNmlPath = CollectionNmlPath,
        HistoryFolder = HistoryFolder,
        PathMappings = [.. PathMappings],
    };
}
