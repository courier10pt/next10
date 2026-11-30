using Next.Modulo;
using Next.Tonality;

namespace Next.Session.KeyIndex;

/// <summary>Indexes items by pitched note with a resolution of one cent.</summary>
public sealed class PitchedNoteIndex<T> where T : IEquatable<T>
{
    public const int CentimesCount = 1200;

    private readonly CyclicIndex<T> chain;

    public PitchedNoteIndex(Func<T, PitchedNote> getPitchedNote)
    {
        ArgumentNullException.ThrowIfNull(getPitchedNote);
        chain = new CyclicIndex<T>(CentimesCount, t => ToCentime(getPitchedNote(t)));
    }

    public void Put(T item) => chain.Put(item);

    public bool Remove(T item) => chain.Remove(item);

    public IEnumerable<T> GetSection(PitchedNote pitchedNote) => chain.GetSection(ToCentime(pitchedNote));

    public IEnumerable<T> GetSlice(PitchedNote centre, CentimeOffset maxOffset) =>
        chain.GetSlice((int)Math.Round(100 * centre.Value), (int)Math.Round(maxOffset.Value));

    public void Clear() => chain.Clear();

    private static int ToCentime(PitchedNote pitchedNote) =>
        ((int)Math.Round(pitchedNote.Value * 100.0)).Modulo(CentimesCount);
}
