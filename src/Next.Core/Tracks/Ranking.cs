namespace Next.Tracks;

/// <summary>Track ranking: no value, or 0-5 stars.</summary>
public readonly struct Ranking : IEquatable<Ranking>
{
    public static readonly Ranking Empty = default;

    public Ranking(int? value)
    {
        if (value is < 0 or > 5)
            throw new ArgumentOutOfRangeException(nameof(value), value, "Ranking must be null or in range 0-5");
        Value = value;
    }

    public int? Value { get; }

    public bool HasValue => Value.HasValue;

    public static Ranking FromTraktor(int traktorRank)
    {
        // Traktor uses 5 stars, yet 8 distinct ranking values are found:
        // 000, 001, 051, 102, 153, 196, 204, 255
        return traktorRank switch
        {
            255 => new Ranking(5),
            >= 196 => new Ranking(4),
            >= 153 => new Ranking(3),
            >= 102 => new Ranking(2),
            >= 51 => new Ranking(1),
            >= 1 => new Ranking(0),
            _ => Empty
        };
    }

    public static implicit operator int?(Ranking r) => r.Value;

    public bool Equals(Ranking other) => Value == other.Value;

    public override bool Equals(object? obj) => obj is Ranking other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode();

    public static bool operator ==(Ranking a, Ranking b) => a.Equals(b);

    public static bool operator !=(Ranking a, Ranking b) => !a.Equals(b);

    public override string ToString() => Value?.ToString() ?? string.Empty;
}
