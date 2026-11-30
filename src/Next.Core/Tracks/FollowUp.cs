namespace Next.Tracks;

/// <summary>A suggestion that track <see cref="To"/> works well after track <see cref="From"/>.</summary>
public sealed class FollowUp : IComparable<FollowUp>, IEquatable<FollowUp>
{
    public FollowUp(TrackFile from, TrackFile to, FollowUpRating rating = FollowUpRating.TryIt, string? remark = "")
    {
        if (from.Equals(to))
            throw new ArgumentException("A followup cannot refer to the track it starts from", nameof(to));

        From = from;
        To = to;
        Rating = rating;
        Remark = remark ?? string.Empty;
    }

    public TrackFile From { get; }
    public TrackFile To { get; }
    public FollowUpRating Rating { get; private set; }
    public string Remark { get; private set; }

    public void Update(FollowUpRating rating, string? remark)
    {
        Rating = rating;
        Remark = remark ?? string.Empty;
    }

    public static int Compare(FollowUp? a, FollowUp? b)
    {
        if (ReferenceEquals(a, b)) return 0;
        if (a is null) return -1;
        if (b is null) return 1;

        var outcome = a.From.CompareTo(b.From);
        if (outcome != 0) return outcome;
        outcome = string.Compare(a.To.Artist, b.To.Artist, StringComparison.OrdinalIgnoreCase);
        if (outcome != 0) return outcome;
        outcome = string.Compare(a.To.Title, b.To.Title, StringComparison.OrdinalIgnoreCase);
        if (outcome != 0) return outcome;
        return a.To.CompareTo(b.To);
    }

    public static readonly IComparer<FollowUp> Comparer = Comparer<FollowUp>.Create(Compare);

    public int CompareTo(FollowUp? other) => Compare(this, other);

    public bool Equals(FollowUp? other) => other is not null && From.Equals(other.From) && To.Equals(other.To);

    public override bool Equals(object? obj) => Equals(obj as FollowUp);

    public override int GetHashCode() => HashCode.Combine(From, To);
}
