using Next.Tonality;

namespace Next.Tracks;

public class TrackFile : ITrackFile, IEquatable<TrackFile>, IComparable<TrackFile>
{
    private const string WorldMusicFolder = "releases-world-music";

    private readonly SortedSet<FollowUp> followUps = new();
    private readonly SortedSet<Tag> tags = new();

    public TrackFile(
        string path,
        string artist,
        string title,
        string? releaseTitle,
        string? releaseTrackId,
        double bpm,
        DMKey? key = null,
        DateTime? importDate = null,
        IEnumerable<Tag>? tags = null,
        bool isNotFound = false,
        Ranking ranking = default,
        string? comment = "",
        DateTime? commentDateModified = null,
        int databaseId = -1)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        Path = path;
        FileType = TrackPath.GetFileType(path);
        IsWorldMusic = TrackPath.HasDirectorySegment(path, WorldMusicFolder);
        Artist = artist ?? string.Empty;
        Title = title ?? string.Empty;
        ReleaseTitle = releaseTitle;
        ReleaseTrackId = releaseTrackId;
        SetKeyAndTempo(key, bpm);
        ImportDate = importDate;
        Comment = comment;
        CommentDateModified = commentDateModified;
        Ranking = ranking;
        DatabaseId = databaseId;
        IsNotFound = isNotFound;

        foreach (var tag in tags ?? [])
            AddTag(tag);
    }

    public string Path { get; }
    public string FileName => TrackPath.GetFileName(Path);
    public string Extension => TrackPath.GetExtension(Path);
    public FileTypes FileType { get; }
    public bool IsWorldMusic { get; }

    public int DatabaseId { get; set; }
    public string Artist { get; private set; }
    public string Title { get; private set; }
    public string? ReleaseTitle { get; private set; }
    public string? ReleaseTrackId { get; private set; }
    public double BPM { get; private set; }
    public string? Comment { get; private set; }
    public DateTime? CommentDateModified { get; private set; }
    public DMKey? Key { get; private set; }
    public DMFloatKey? N100Key { get; private set; }
    public OpenKeyCode? OpenKeyCode { get; private set; }
    public DateTime? ImportDate { get; private set; }
    public Ranking Ranking { get; set; }

    /// <summary>True for placeholder tracks that are referenced (e.g. in a playlist) but not in the collection.</summary>
    public bool IsNotFound { get; }

    public string ArtistTitle => IsNotFound ? Path : $"{Artist} - {Title}";

    public Centime? N100PhasePerCent => N100Key?.KeyPhasePercent;

    public IReadOnlyCollection<Tag> Tags => tags;
    public IReadOnlyCollection<FollowUp> FollowUps => followUps;

    public bool AddTag(Tag tag) => tags.Add(tag);
    public bool RemoveTag(Tag tag) => tags.Remove(tag);
    public bool HasTag(Tag tag) => tags.Contains(tag);

    public bool AddFollowUp(FollowUp followUp)
    {
        if (!Equals(followUp.From))
            throw new ArgumentException("A followup must start from this track", nameof(followUp));
        return followUps.Add(followUp);
    }

    public bool RemoveFollowUp(FollowUp followUp) => followUps.Remove(followUp);
    public bool HasFollowUp(FollowUp followUp) => followUps.Contains(followUp);

    /// <summary>
    /// Takes over the metadata of <paramref name="source"/>, e.g. after re-importing the Traktor collection.
    /// A comment with a modification date was set deliberately (e.g. imported from the file's tags, which
    /// Traktor does not pick up after the initial import) and is kept.
    /// </summary>
    public void UpdateMetadata(IBaseTrackFile source)
    {
        if (!string.Equals(source.Path, Path, StringComparison.Ordinal))
            throw new ArgumentException("Metadata can only be taken over from the same file", nameof(source));

        Artist = source.Artist;
        Title = source.Title;
        ReleaseTitle = source.ReleaseTitle;
        ReleaseTrackId = source.ReleaseTrackId;
        SetKeyAndTempo(source.Key, source.BPM);
        ImportDate = source.ImportDate;
        Ranking = source.Ranking;

        if (!CommentDateModified.HasValue)
            Comment = source.Comment;
    }

    /// <summary>A detached copy of this track (without tags and follow-ups) with the metadata of <paramref name="source"/> applied.</summary>
    public TrackFile CopyWithMetadata(IBaseTrackFile source)
    {
        var copy = new TrackFile(Path, Artist, Title, ReleaseTitle, ReleaseTrackId, BPM, Key, ImportDate,
            ranking: Ranking, comment: Comment, commentDateModified: CommentDateModified, databaseId: DatabaseId);
        copy.UpdateMetadata(source);
        return copy;
    }

    /// <summary>True when <see cref="UpdateMetadata"/> with <paramref name="source"/> would change anything.</summary>
    public bool MetadataDiffers(IBaseTrackFile source) =>
        !this.PropertiesEqual(source, ignoreComment: CommentDateModified.HasValue);

    private void SetKeyAndTempo(DMKey? key, double bpm)
    {
        Key = key;
        BPM = bpm;
        N100Key = this.DeriveN100Key();
        OpenKeyCode = key is null ? null : OpenKeyCode.FromDMKey(key);
    }

    public void UpdateComment(string? comment, DateTime? dateModified = null)
    {
        Comment = comment;
        CommentDateModified = dateModified;
    }

    public static TrackFile NotFound(string path) =>
        new(path, path, Dashes, Dashes, Dashes, 1.0, isNotFound: true);

    private static readonly string Dashes = new('-', 15);

    #region Equality and ordering (by path)

    public bool Equals(TrackFile? other) => other is not null && string.Equals(Path, other.Path, StringComparison.Ordinal);

    public override bool Equals(object? obj) => Equals(obj as TrackFile);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Path);

    public static bool operator ==(TrackFile? a, TrackFile? b) => a is null ? b is null : a.Equals(b);

    public static bool operator !=(TrackFile? a, TrackFile? b) => !(a == b);

    public int CompareTo(TrackFile? other)
    {
        if (other is null) return 1;
        var outcome = StringComparer.OrdinalIgnoreCase.Compare(Path, other.Path);
        return outcome != 0 ? outcome : StringComparer.Ordinal.Compare(Path, other.Path);
    }

    #endregion

    public override string ToString() => ArtistTitle;
}
