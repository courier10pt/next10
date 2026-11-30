namespace Next.Tonality;

public static class CompatibleKeysExtension
{
    private static readonly int[] FifthAndFourth = [+7, -7];

    public static DMKey GetTonalRelative(this DMKey key)
    {
        var offset = key.Tonality.IsMajor ? -3 : 3;
        return new DMKey(key.Note + offset, DMTonality.Other(key.Tonality));
    }

    public static IEnumerable<DMKey> GetCompatibleKeys(this DMKey originKey, bool includeTTNeighbors = false)
    {
        yield return originKey;
        yield return originKey.GetTonalRelative();

        foreach (var offset in FifthAndFourth)
        {
            var offsetKey = new DMKey(originKey.Note + offset, originKey.Tonality);
            yield return offsetKey;

            if (includeTTNeighbors)
                yield return offsetKey.GetTonalRelative();
        }
    }

    public static DMFloatKey GetTonalRelative(this DMFloatKey dmf)
    {
        var offset = dmf.Tonality.IsMajor ? -3.0 : +3.0;
        return new DMFloatKey(dmf.RootNote + offset, DMTonality.Other(dmf.Tonality));
    }

    public static IEnumerable<DMFloatKey> GetCompatibleKeys(this DMFloatKey originKey, bool includeTTNeighbors = false)
    {
        yield return originKey;
        yield return originKey.GetTonalRelative();

        foreach (int offset in FifthAndFourth)
        {
            var offsetKey = new DMFloatKey(originKey.RootNote + offset, originKey.Tonality);
            yield return offsetKey;

            if (includeTTNeighbors)
                yield return offsetKey.GetTonalRelative();
        }
    }
}
