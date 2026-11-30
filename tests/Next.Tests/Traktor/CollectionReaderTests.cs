using Next.Traktor.Nml;

namespace Next.Tests.Traktor;

public class CollectionReaderTests
{
    [Fact]
    public void ReadsMiniCollection()
    {
        var results = CollectionReader.Read(TestFiles.MiniCollection).ToList();

        Assert.Equal(34, results.Count);
        Assert.All(results, r => Assert.Equal(EntryReadStatus.Ok, r.Status));
        Assert.Equal(8560, CollectionReader.ReadEntryCount(TestFiles.MiniCollection)); // trimmed copy of a real collection

        var anotherDay = results.Select(r => r.Entry!).Single(e => e.Title == "Another Day");
        Assert.Equal(@"M:\music\releases\4-hero---creating-patterns\05---4-hero---another-day.flac", anotherDay.Path);
        Assert.Equal("4 Hero", anotherDay.Artist);
        Assert.Equal("Creating Patterns", anotherDay.ReleaseTitle);
        Assert.Equal("5", anotherDay.ReleaseTrackId);
        Assert.Equal(150.434006, anotherDay.BPM, 6);
        Assert.Equal("8m", anotherDay.OpenKeyCode?.Code);
        Assert.Equal(new DateTime(2014, 5, 28), anotherDay.ImportDate);
    }

    [Fact]
    public void TraktorPathsMatchBetweenLocationAndPrimaryKey()
    {
        var fromLocation = TraktorPath.FromLocation("M:", "/:music/:releases/:x/:", "01.flac");
        var fromKey = TraktorPath.FromPrimaryKey("M:/:music/:releases/:x/:01.flac");
        Assert.Equal(@"M:\music\releases\x\01.flac", fromLocation);
        Assert.Equal(fromLocation, fromKey);
    }

    [Fact]
    public void SkipsFactoryContentAndKeylessEntriesAndReportsErrors()
    {
        using var temp = new TempDirectory();
        var path = temp.WriteFile("c.nml", """
            <?xml version="1.0" encoding="UTF-8" standalone="no" ?>
            <NML VERSION="19"><COLLECTION ENTRIES="4">
            <ENTRY TITLE="Loop" ARTIST="Native Instruments"><LOCATION DIR="/:f/:" FILE="a.mp3" VOLUME="C:"/><MUSICAL_KEY VALUE="1"/></ENTRY>
            <ENTRY TITLE="No key" ARTIST="X"><LOCATION DIR="/:m/:" FILE="b.mp3" VOLUME="M:"/></ENTRY>
            <ENTRY TITLE="" ARTIST=""><LOCATION DIR="/:m/:" FILE="c.mp3" VOLUME="M:"/></ENTRY>
            <ENTRY TITLE="Key from info" ARTIST="Y"><LOCATION DIR="/:m/:" FILE="d.mp3" VOLUME="M:"/><INFO KEY="10m" RANKING="255" IMPORT_DATE="2020/12/1"/><TEMPO BPM="128,5"/></ENTRY>
            </COLLECTION></NML>
            """);

        var results = CollectionReader.Read(path).ToList();

        Assert.Equal(
            [EntryReadStatus.SkippedFactoryContent, EntryReadStatus.SkippedMissingKey, EntryReadStatus.Failed, EntryReadStatus.Ok],
            results.Select(r => r.Status));
        var entry = results[3].Entry!;
        Assert.Equal("10m", entry.OpenKeyCode?.Code);
        Assert.Equal(5, entry.Ranking.Value);
        Assert.Equal(new DateTime(2020, 12, 1), entry.ImportDate);
        Assert.Equal(0, entry.BPM); // malformed (non-invariant) number
    }

    [Fact]
    public void ReadsPlaylistsWithFolderPaths()
    {
        using var temp = new TempDirectory();
        var path = temp.WriteFile("p.nml", """
            <?xml version="1.0" encoding="UTF-8" standalone="no" ?>
            <NML VERSION="19"><COLLECTION ENTRIES="0"></COLLECTION>
            <PLAYLISTS><NODE TYPE="FOLDER" NAME="$ROOT"><SUBNODES COUNT="2">
              <NODE TYPE="FOLDER" NAME="Africa"><SUBNODES COUNT="1">
                <NODE TYPE="PLAYLIST" NAME="Afters"><PLAYLIST ENTRIES="1" TYPE="LIST">
                  <ENTRY><PRIMARYKEY TYPE="TRACK" KEY="M:/:music/:a.flac"></PRIMARYKEY></ENTRY>
                </PLAYLIST></NODE>
              </SUBNODES></NODE>
              <NODE TYPE="PLAYLIST" NAME="_LOOPS"><PLAYLIST ENTRIES="0" TYPE="LIST"></PLAYLIST></NODE>
            </SUBNODES></NODE></PLAYLISTS></NML>
            """);

        var playlist = Assert.Single(PlaylistReader.Read(path));
        Assert.Equal("Africa/Afters", playlist.Path);
        Assert.Equal(@"M:\music\a.flac", Assert.Single(playlist.Items).Path);
    }
}
