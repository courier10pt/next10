namespace Next.Tonality;

/// <summary>A key whose root note may be fractional, e.g. after pitching.</summary>
public class DMFloatKey : IEquatable<DMFloatKey>
{
    public DMFloatKey(PitchedNote rootNote, DMTonality tonality)
    {
        Tonality = tonality;
        RootNote = rootNote;
        KeyPhasePercent = new Centime(rootNote);
    }

    public DMTonality Tonality { get; }
    public PitchedNote RootNote { get; }
    public bool IsMajor => Tonality.IsMajor;
    public Centime KeyPhasePercent { get; }

    public static DMFloatKey FromDMKey(DMKey dmKey) => new(new PitchedNote(dmKey.Note), dmKey.Tonality);

    public bool Equals(DMFloatKey? other) =>
        other is not null && RootNote.Value == other.RootNote.Value && Tonality == other.Tonality;

    public override bool Equals(object? obj) => Equals(obj as DMFloatKey);

    public override int GetHashCode() => HashCode.Combine(RootNote.Value, Tonality);

    public static bool operator ==(DMFloatKey? a, DMFloatKey? b) => a is null ? b is null : a.Equals(b);

    public static bool operator !=(DMFloatKey? a, DMFloatKey? b) => !(a == b);

    public override string ToString() => $"{RootNote} {Tonality.Name}";
}
