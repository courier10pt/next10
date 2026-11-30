using Next.Tonality;
using Next.Tracks;

namespace Next.Tests.Core;

public class TrackFileTests
{
    private static TrackFile Track(string path = @"M:\music\releases\x\01.flac", string comment = "", DateTime? commentDate = null, double bpm = 120) =>
        new(path, "Artist", "Title", "Release", "1", bpm, new OpenKeyCode("8m").ToDMKey(),
            importDate: new DateTime(2020, 1, 1), comment: comment, commentDateModified: commentDate);

    [Fact]
    public void EqualityIsByPath()
    {
        Assert.Equal(Track(), Track());
        Assert.True(Track() == Track());
        Assert.NotEqual(Track(), Track(@"M:\music\releases\x\02.flac"));
    }

    [Fact]
    public void DerivesFileTypeAndWorldMusicFromWindowsPath()
    {
        var track = Track(@"M:\music\releases-world-music\x\01.FLAC");
        Assert.Equal(FileTypes.FLAC, track.FileType);
        Assert.True(track.IsWorldMusic);
        Assert.Equal("01.FLAC", track.FileName);
        Assert.False(Track().IsWorldMusic);
    }

    [Fact]
    public void UpdateMetadataKeepsDeliberatelySetComment()
    {
        var track = Track(comment: "from file tags", commentDate: new DateTime(2023, 6, 14));
        var incoming = Track(comment: "from traktor", bpm: 125);

        Assert.True(track.MetadataDiffers(incoming));
        track.UpdateMetadata(incoming);

        Assert.Equal(125, track.BPM);
        Assert.Equal("from file tags", track.Comment);
        Assert.NotNull(track.N100Key);
    }

    [Fact]
    public void UpdateMetadataTakesCommentWithoutModificationDate()
    {
        var track = Track(comment: "old");
        track.UpdateMetadata(Track(comment: "new"));
        Assert.Equal("new", track.Comment);
    }

    [Fact]
    public void FollowUpsAreOrderedByTarget()
    {
        var from = Track(@"M:\a.flac");
        var b = new TrackFile(@"M:\b.flac", "B", "x", null, null, 120, new OpenKeyCode("1d").ToDMKey());
        var a = new TrackFile(@"M:\c.flac", "A", "x", null, null, 120, new OpenKeyCode("1d").ToDMKey());
        from.AddFollowUp(new FollowUp(from, b));
        from.AddFollowUp(new FollowUp(from, a));

        Assert.Equal(["A", "B"], from.FollowUps.Select(f => f.To.Artist));
    }
}
