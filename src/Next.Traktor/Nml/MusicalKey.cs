using Next.Tonality;

namespace Next.Traktor.Nml;

/// <summary>Traktor's <c>MUSICAL_KEY VALUE</c>: 0-11 major keys, 12-23 minor keys, starting at C.</summary>
public static class MusicalKey
{
    private static readonly IReadOnlyDictionary<int, DMKey> DMKeyPerNumber = new Dictionary<int, string>
    {
        { 0, "1d" }, { 7, "2d" }, { 2, "3d" }, { 9, "4d" }, { 4, "5d" }, { 11, "6d" },
        { 6, "7d" }, { 1, "8d" }, { 8, "9d" }, { 3, "10d" }, { 10, "11d" }, { 5, "12d" },
        { 21, "1m" }, { 16, "2m" }, { 23, "3m" }, { 18, "4m" }, { 13, "5m" }, { 20, "6m" },
        { 15, "7m" }, { 22, "8m" }, { 17, "9m" }, { 12, "10m" }, { 19, "11m" }, { 14, "12m" },
    }.ToDictionary(kv => kv.Key, kv => new OpenKeyCode(kv.Value).ToDMKey());

    public static DMKey? ToDMKey(int value) => DMKeyPerNumber.GetValueOrDefault(value);

    public static DMKey? Parse(string? value) =>
        int.TryParse(value, out var number) ? ToDMKey(number) : null;
}
