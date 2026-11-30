namespace Next.Tonality;

public sealed class DMPitchedKey : DMFloatKey
{
    public static readonly double SemitoneFactor = Math.Pow(2.0, 1.0 / 12.0);

    public DMPitchedKey(PitchedNote pitchedNote, DMTonality tonality, PitchedNote originNote)
        : base(pitchedNote, tonality)
    {
        OriginNote = originNote;
    }

    public PitchedNote OriginNote { get; }

    public static DMPitchedKey Create(DMKey key, double tempoFactor)
    {
        var originRootNote = new PitchedNote(key.Note);
        var semitoneOffset = Math.Log(tempoFactor, SemitoneFactor);
        var pitchedRootNote = originRootNote + semitoneOffset;
        return new DMPitchedKey(pitchedRootNote, key.Tonality, originRootNote);
    }
}
