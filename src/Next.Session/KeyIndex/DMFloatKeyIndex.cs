using Next.Tonality;

namespace Next.Session.KeyIndex;

/// <summary>Indexes items by (fractional) key, per tonality.</summary>
public sealed class DMFloatKeyIndex<T> where T : IEquatable<T>
{
    private readonly Dictionary<DMTonality, PitchedNoteIndex<T>> indexPerTonality;
    private readonly Func<T, DMFloatKey?> getKey;

    public DMFloatKeyIndex(Func<T, DMFloatKey?> getKey)
    {
        this.getKey = getKey ?? throw new ArgumentNullException(nameof(getKey));
        indexPerTonality = new[] { DMTonality.Major, DMTonality.Minor }
            .ToDictionary(t => t, _ => new PitchedNoteIndex<T>(t => getKey(t)!.RootNote));
    }

    public void Put(T item)
    {
        if (getKey(item) is { } key)
            indexPerTonality[key.Tonality].Put(item);
    }

    public void Remove(T item)
    {
        if (getKey(item) is { } key)
            indexPerTonality[key.Tonality].Remove(item);
    }

    public IEnumerable<T> GetSlice(DMFloatKey centre, CentimeOffset maxDeviation) =>
        indexPerTonality[centre.Tonality].GetSlice(centre.RootNote, maxDeviation);

    public void Reset()
    {
        foreach (var index in indexPerTonality.Values)
            index.Clear();
    }
}
