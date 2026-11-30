using Next.Modulo;

namespace Next.Session.KeyIndex;

/// <summary>Array with circular indexing.</summary>
public sealed class Circularr<T>(T[] items)
{
    public T this[int index] => items[index.Modulo(items.Length)];

    public IEnumerable<T> GetSlice(int center, int maxDeviation)
    {
        if (maxDeviation < 0 || maxDeviation >= Math.Floor(items.Length / 2.0))
            throw new ArgumentOutOfRangeException(nameof(maxDeviation));

        int current = center - maxDeviation;
        for (int remaining = 2 * maxDeviation + 1; remaining > 0; remaining--)
            yield return this[current++];
    }
}
