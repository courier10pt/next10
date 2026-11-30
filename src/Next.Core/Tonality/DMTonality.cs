namespace Next.Tonality;

/// <summary>Dur (major, "d") or Moll (minor, "m").</summary>
public readonly struct DMTonality : IEquatable<DMTonality>, IComparable<DMTonality>
{
    public static readonly IReadOnlyList<string> Names = ["d", "m"];

    public static readonly DMTonality Major = new(0);
    public static readonly DMTonality Minor = new(1);

    private readonly int index;

    private DMTonality(int index) => this.index = index;

    public string Name => Names[index];

    public bool IsMajor => index == 0;

    public static DMTonality PerName(string name) => name.ToLowerInvariant() switch
    {
        "d" => Major,
        "m" => Minor,
        _ => throw new ArgumentException($"Unknown tonality `{name}`", nameof(name))
    };

    public static bool TryParse(string? name, out DMTonality tonality)
    {
        switch (name?.ToLowerInvariant())
        {
            case "d": tonality = Major; return true;
            case "m": tonality = Minor; return true;
            default: tonality = default; return false;
        }
    }

    public static DMTonality Other(DMTonality tonality) => tonality.IsMajor ? Minor : Major;

    public bool Equals(DMTonality other) => index == other.index;

    public override bool Equals(object? obj) => obj is DMTonality other && Equals(other);

    public override int GetHashCode() => index;

    public int CompareTo(DMTonality other) => index.CompareTo(other.index);

    public static bool operator ==(DMTonality a, DMTonality b) => a.Equals(b);

    public static bool operator !=(DMTonality a, DMTonality b) => !a.Equals(b);

    public override string ToString() => Name;
}
