namespace Next.Tonality;

/// <summary>A musical key: root note plus dur/moll tonality.</summary>
public sealed class DMKey : IEquatable<DMKey>, IComparable<DMKey>
{
    public DMKey(Note12 note, DMTonality tonality)
    {
        Note = note;
        Tonality = tonality;
    }

    public Note12 Note { get; }
    public DMTonality Tonality { get; }

    public bool Equals(DMKey? other) =>
        other is not null && Note.Equals(other.Note) && Tonality == other.Tonality;

    public override bool Equals(object? obj) => Equals(obj as DMKey);

    public override int GetHashCode() => (int)Note.Value + (Tonality.IsMajor ? 0 : 12);

    public static bool operator ==(DMKey? a, DMKey? b) => a is null ? b is null : a.Equals(b);

    public static bool operator !=(DMKey? a, DMKey? b) => !(a == b);

    public int CompareTo(DMKey? other)
    {
        if (other is null) return 1;
        var noteOutcome = Note.Value.CompareTo(other.Note.Value);
        return noteOutcome != 0 ? noteOutcome : Tonality.CompareTo(other.Tonality);
    }

    public override string ToString() => $"{Note.Value}{Tonality.Name}";
}
