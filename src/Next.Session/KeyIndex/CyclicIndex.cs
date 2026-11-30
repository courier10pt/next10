using Next.Modulo;

namespace Next.Session.KeyIndex;

/// <summary>Buckets items by an integer id modulo <c>size</c>; slices wrap around.</summary>
public sealed class CyclicIndex<T> where T : IEquatable<T>
{
    private readonly List<T>?[] buckets;
    private readonly Circularr<List<T>?> bucketCycle;
    private readonly Func<T, int> getBucket;

    public CyclicIndex(int size, Func<T, int> getId)
    {
        ArgumentNullException.ThrowIfNull(getId);
        buckets = new List<T>?[size];
        bucketCycle = new Circularr<List<T>?>(buckets);
        getBucket = item => getId(item).Modulo(size);
    }

    public void Put(T item) => (buckets[getBucket(item)] ??= []).Add(item);

    public bool Remove(T item) => buckets[getBucket(item)]?.Remove(item) ?? false;

    public IEnumerable<T> GetSection(int id) => bucketCycle[id] ?? [];

    public IEnumerable<T> GetSlice(int centre, int offset) =>
        bucketCycle.GetSlice(centre, offset).SelectMany(bucket => bucket ?? []);

    public void Clear()
    {
        foreach (var bucket in buckets)
            bucket?.Clear();
    }
}
