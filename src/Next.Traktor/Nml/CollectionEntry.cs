using System.Globalization;
using System.Xml.Linq;
using Next.Tonality;
using Next.Tracks;

namespace Next.Traktor.Nml;

/// <summary>An <c>ENTRY</c> in the <c>COLLECTION</c> of a Traktor NML file.</summary>
public sealed class CollectionEntry : IBaseTrackFile
{
    public required string Path { get; init; }
    public required string Artist { get; init; }
    public required string Title { get; init; }
    public string? ReleaseTitle { get; init; }
    public string? ReleaseTrackId { get; init; }
    public double BPM { get; init; }
    public string? Comment { get; init; }
    public DateTime? ImportDate { get; init; }
    public DMKey? Key { get; init; }
    public OpenKeyCode? OpenKeyCode => Key is null ? null : OpenKeyCode.FromDMKey(Key);
    public Ranking Ranking { get; init; }
    public string? Genre { get; init; }
    public int? PlayCount { get; init; }
    public DateTime? LastPlayed { get; init; }
    public TimeSpan? PlayTime { get; init; }

    public bool IsFactoryContent => Artist == "Native Instruments";

    public TrackFile ToTrackFile() => new(
        Path, Artist, Title, ReleaseTitle, ReleaseTrackId, BPM, Key,
        importDate: ImportDate, ranking: Ranking, comment: Comment);

    /// <exception cref="FormatException">When the entry lacks a location or both artist and title.</exception>
    public static CollectionEntry FromXElement(XElement entry)
    {
        var location = entry.Element("LOCATION") ?? throw new FormatException("Location element not found");
        var path = TraktorPath.FromLocation(
            (string?)location.Attribute("VOLUME"), (string?)location.Attribute("DIR"), (string?)location.Attribute("FILE"));

        var artist = (string?)entry.Attribute("ARTIST") ?? "";
        var title = (string?)entry.Attribute("TITLE") ?? "";
        if (string.IsNullOrWhiteSpace(artist) && string.IsNullOrWhiteSpace(title))
            throw new FormatException($"Artist and title are both empty for {path}");

        var bpm = ParseDouble((string?)entry.Element("TEMPO")?.Attribute("BPM")) ?? 0.0;

        var album = entry.Element("ALBUM");
        var info = entry.Element("INFO");

        var key = MusicalKey.Parse((string?)entry.Element("MUSICAL_KEY")?.Attribute("VALUE"));
        if (key is null && OpenKeyCode.TryParse((string?)info?.Attribute("KEY"), out var openKeyCode))
            key = openKeyCode.ToDMKey();

        var ranking = int.TryParse((string?)info?.Attribute("RANKING"), out var traktorRanking)
            ? Ranking.FromTraktor(traktorRanking)
            : Ranking.Empty;

        var playTime = ParseDouble((string?)info?.Attribute("PLAYTIME_FLOAT")) ?? ParseDouble((string?)info?.Attribute("PLAYTIME"));

        return new CollectionEntry
        {
            Path = path,
            Artist = artist,
            Title = title,
            ReleaseTitle = (string?)album?.Attribute("TITLE"),
            ReleaseTrackId = (string?)album?.Attribute("TRACK"),
            BPM = bpm,
            Key = key,
            Comment = (string?)info?.Attribute("COMMENT") ?? string.Empty,
            ImportDate = ParseDate((string?)info?.Attribute("IMPORT_DATE")),
            Ranking = ranking,
            Genre = (string?)info?.Attribute("GENRE"),
            PlayCount = int.TryParse((string?)info?.Attribute("PLAYCOUNT"), out var playCount) ? playCount : null,
            LastPlayed = ParseDate((string?)info?.Attribute("LAST_PLAYED")),
            PlayTime = playTime is null ? null : TimeSpan.FromSeconds(playTime.Value),
        };
    }

    private static double? ParseDouble(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) ? result : null;

    /// <summary>Traktor dates look like <c>2014/2/6</c>.</summary>
    internal static DateTime? ParseDate(string? value) =>
        DateTime.TryParseExact(value, "yyyy/M/d", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)
            ? result
            : null;
}
