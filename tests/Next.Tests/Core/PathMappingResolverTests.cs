using Next.Paths;

namespace Next.Tests.Core;

public class PathMappingResolverTests
{
    private static string Host(string path) => path.Replace('/', Path.DirectorySeparatorChar);

    [Fact]
    public void MapsVolume()
    {
        var resolver = new PathMappingResolver([new PathMapping("M:", "/mnt/ntfs")]);
        Assert.Equal(Host("/mnt/ntfs/music/releases/a.flac"), resolver.Resolve(@"M:\music\releases\a.flac"));
    }

    [Fact]
    public void LongestPrefixWinsAndMatchingIsCaseInsensitive()
    {
        var resolver = new PathMappingResolver(
        [
            new PathMapping("M:", "/mnt/ntfs"),
            new PathMapping(@"m:\Music\releases\", "/home/bob/Music/"),
        ]);
        Assert.Equal(Host("/home/bob/Music/x/a.flac"), resolver.Resolve(@"M:\music\releases\x\a.flac"));
        Assert.Equal(Host("/mnt/ntfs/other/b.mp3"), resolver.Resolve(@"M:\other\b.mp3"));
    }

    [Fact]
    public void PrefixMustEndAtSegmentBoundary()
    {
        var resolver = new PathMappingResolver([new PathMapping(@"M:\mus", "/elsewhere")]);
        Assert.Equal(Host("M:/music/a.flac"), resolver.Resolve(@"M:\music\a.flac"));
    }

    [Fact]
    public void BlankMappingsAreIgnored()
    {
        var resolver = new PathMappingResolver([new PathMapping("", "/x"), new PathMapping("M:", " ")]);
        Assert.Equal(Host("M:/a.flac"), resolver.Resolve(@"M:\a.flac"));
    }
}
