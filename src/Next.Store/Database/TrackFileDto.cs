using Next.Tonality;
using Next.Tracks;

namespace Next.Store.Database;

#pragma warning disable IDE1006 // property names match the database columns

/// <summary>Row in the <c>trackfiles</c> table.</summary>
public sealed class TrackFileDto
{
    public long id { get; set; } = -1;
    public string filepath { get; set; } = "";
    public string artist { get; set; } = "";
    public string title { get; set; } = "";
    public string? release_name { get; set; }
    public string? release_track { get; set; }
    public string? comment { get; set; }
    public string? comment_datemodified { get; set; }
    public double? bpm { get; set; }
    public long? rootnote { get; set; }
    public string? dm_tonality { get; set; }
    public string? importdate { get; set; }

    // Derived on import, stored for convenience of external tools.
    public double? n100_rootnote { get; set; }
    public string? openkeycode { get; set; }
    public long? ranking { get; set; }

    public static TrackFileDto From(TrackFile trackFile) => new()
    {
        id = trackFile.DatabaseId,
        filepath = trackFile.Path,
        artist = trackFile.Artist,
        title = trackFile.Title,
        release_name = trackFile.ReleaseTitle,
        release_track = trackFile.ReleaseTrackId,
        comment = trackFile.Comment,
        comment_datemodified = DbDates.ToDb(trackFile.CommentDateModified),
        bpm = trackFile.BPM > 0 ? trackFile.BPM : null,
        rootnote = trackFile.Key is null ? null : (int)trackFile.Key.Note,
        dm_tonality = trackFile.Key?.Tonality.Name ?? string.Empty,
        importdate = DbDates.ToDb(trackFile.ImportDate),
        n100_rootnote = trackFile.N100Key?.RootNote.Value,
        openkeycode = trackFile.OpenKeyCode?.Code ?? string.Empty,
        ranking = trackFile.Ranking.Value,
    };

    public TrackFile ToTrackFile()
    {
        DMKey? key = rootnote is not null && DMTonality.TryParse(dm_tonality, out var tonality)
            ? new DMKey(new Note12((int)rootnote.Value), tonality)
            : null;

        Ranking trackRanking = ranking is >= 0 and <= 5 ? new Ranking((int)ranking.Value) : Ranking.Empty;

        return new TrackFile(
            filepath,
            artist,
            title,
            release_name,
            release_track,
            bpm ?? 0,
            key,
            importDate: DbDates.FromDb(importdate),
            ranking: trackRanking,
            comment: comment,
            commentDateModified: DbDates.FromDb(comment_datemodified),
            databaseId: (int)id);
    }
}
