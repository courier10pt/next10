using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Next.Store.Playlists;
using Next.Traktor.Nml;
using Next.Tracks;

namespace Next.Traktor.History;

/// <summary>A Traktor history file, e.g. <c>history_2023y01m14d_16h11m31s.nml</c>.</summary>
public sealed record HistoryFile(string FilePath, DateTime StartedAt)
{
    public string Name => System.IO.Path.GetFileName(FilePath);
}

/// <summary>A track played during a history session.</summary>
/// <param name="Entry">Metadata of the track as stored in the history file itself.</param>
public sealed record HistoryItem(
    PlaylistItem Item,
    CollectionEntry? Entry,
    DateTime? StartedAt,
    int? Deck,
    TimeSpan? Duration,
    bool PlayedPublic)
{
    public TrackFile? TrackFile => Item.TrackFile;
    public string Path => Item.Path;
    public string Artist => TrackFile?.Artist ?? Entry?.Artist ?? "";
    public string Title => TrackFile?.Title ?? Entry?.Title ?? Item.Path;
}

public sealed record HistorySession(HistoryFile File, IReadOnlyList<HistoryItem> Items);

public static partial class HistoryReader
{
    [GeneratedRegex(@"^history_(\d{4})y(\d{2})m(\d{2})d_(\d{2})h(\d{2})m(\d{2})s\.nml$", RegexOptions.IgnoreCase)]
    private static partial Regex FileNamePattern();

    /// <summary>History files in <paramref name="historyFolder"/>, most recent first.</summary>
    public static IReadOnlyList<HistoryFile> ListFiles(string historyFolder)
    {
        if (!Directory.Exists(historyFolder))
            return [];

        return Directory.EnumerateFiles(historyFolder, "*.nml")
            .Select(path => TryParseFileName(Path.GetFileName(path), out var startedAt) ? new HistoryFile(path, startedAt) : null)
            .OfType<HistoryFile>()
            .OrderByDescending(f => f.StartedAt)
            .ToList();
    }

    public static bool TryParseFileName(string fileName, out DateTime startedAt)
    {
        startedAt = default;
        var match = FileNamePattern().Match(fileName);
        if (!match.Success)
            return false;

        var text = string.Join("-", Enumerable.Range(1, 6).Select(i => match.Groups[i].Value));
        return DateTime.TryParseExact(text, "yyyy-MM-dd-HH-mm-ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out startedAt);
    }

    /// <param name="lookup">Resolves a track path to a track in the collection, if present.</param>
    public static HistorySession Read(HistoryFile file, Func<string, TrackFile?>? lookup = null)
    {
        var entriesPerPath = CollectionReader.Read(file.FilePath)
            .Where(r => r.Entry is not null)
            .GroupBy(r => r.Entry!.Path, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Entry!, StringComparer.Ordinal);

        var playlists = PlaylistReader.ReadPlaylistsElement(file.FilePath);
        var playlistEntries = playlists?.Descendants("PLAYLIST").FirstOrDefault()?.Elements("ENTRY") ?? [];

        var items = new List<HistoryItem>();
        foreach (var entry in playlistEntries)
        {
            var item = PlaylistReader.ToItem(entry, lookup);
            if (item is null)
                continue;

            var data = entry.Element("EXTENDEDDATA");
            items.Add(new HistoryItem(
                item,
                entriesPerPath.GetValueOrDefault(item.Path),
                DecodeStart((string?)data?.Attribute("STARTDATE"), (string?)data?.Attribute("STARTTIME")),
                int.TryParse((string?)data?.Attribute("DECK"), out var deck) ? deck : null,
                double.TryParse((string?)data?.Attribute("DURATION"), NumberStyles.Float, CultureInfo.InvariantCulture, out var duration)
                    ? TimeSpan.FromSeconds(duration)
                    : null,
                (string?)data?.Attribute("PLAYEDPUBLIC") == "1"));
        }

        return new HistorySession(file, items);
    }

    /// <summary>
    /// <c>STARTDATE</c> packs the date as <c>(year &lt;&lt; 16) | (month &lt;&lt; 8) | day</c>;
    /// <c>STARTTIME</c> is the number of seconds since midnight.
    /// </summary>
    internal static DateTime? DecodeStart(string? startDate, string? startTime)
    {
        if (!int.TryParse(startDate, out var packed))
            return null;

        int year = packed >> 16, month = (packed >> 8) & 0xFF, day = packed & 0xFF;
        if (year is < 1 or > 9999 || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
            return null;

        var date = new DateTime(year, month, day);
        return int.TryParse(startTime, out var seconds) && seconds is >= 0 and < 86400
            ? date.AddSeconds(seconds)
            : date;
    }
}
