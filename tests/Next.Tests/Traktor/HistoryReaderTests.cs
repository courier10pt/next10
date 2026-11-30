using Next.Traktor.History;

namespace Next.Tests.Traktor;

public class HistoryReaderTests
{
    [Fact]
    public void ParsesFileName()
    {
        Assert.True(HistoryReader.TryParseFileName("history_2023y01m14d_16h11m31s.nml", out var startedAt));
        Assert.Equal(new DateTime(2023, 1, 14, 16, 11, 31), startedAt);
        Assert.False(HistoryReader.TryParseFileName("collection.nml", out _));
    }

    [Fact]
    public void DecodesPackedStartDateAndTime() =>
        Assert.Equal(new DateTime(2023, 1, 14, 15, 38, 14), HistoryReader.DecodeStart("132579598", "56294"));

    [Fact]
    public void ListsAndReadsHistory()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("history_2023y01m14d_16h11m31s.nml", """
            <?xml version="1.0" encoding="UTF-8" standalone="no" ?>
            <NML VERSION="19"><COLLECTION ENTRIES="1">
            <ENTRY TITLE="Meditive Fusion" ARTIST="Silent Phase"><LOCATION DIR="/:music/:x/:" FILE="03.flac" VOLUME="M:"/><MUSICAL_KEY VALUE="18"/></ENTRY>
            </COLLECTION>
            <PLAYLISTS><NODE TYPE="FOLDER" NAME="$ROOT"><SUBNODES COUNT="1"><NODE TYPE="PLAYLIST" NAME="HISTORY">
            <PLAYLIST ENTRIES="2" TYPE="PROTOCOL">
            <ENTRY><PRIMARYKEY TYPE="TRACK" KEY="M:/:music/:x/:03.flac"></PRIMARYKEY>
            <EXTENDEDDATA DECK="0" DURATION="112.5" EXTENDEDTYPE="HistoryData" PLAYEDPUBLIC="1" STARTDATE="132579598" STARTTIME="56294"></EXTENDEDDATA></ENTRY>
            <ENTRY><PRIMARYKEY TYPE="TRACK" KEY="M:/:music/:x/:04.flac"></PRIMARYKEY></ENTRY>
            </PLAYLIST></NODE></SUBNODES></NODE></PLAYLISTS></NML>
            """);
        temp.WriteFile("history_2023y02m01d_20h00m00s.nml", "<NML/>");
        temp.WriteFile("notes.nml", "<NML/>");

        var files = HistoryReader.ListFiles(temp.Path);
        Assert.Equal(["history_2023y02m01d_20h00m00s.nml", "history_2023y01m14d_16h11m31s.nml"], files.Select(f => f.Name));

        var session = HistoryReader.Read(files[1]);
        Assert.Equal(2, session.Items.Count);
        var first = session.Items[0];
        Assert.Equal("Silent Phase", first.Artist);
        Assert.Equal(new DateTime(2023, 1, 14, 15, 38, 14), first.StartedAt);
        Assert.Equal(0, first.Deck);
        Assert.Equal(TimeSpan.FromSeconds(112.5), first.Duration);
        Assert.True(first.PlayedPublic);
        Assert.Null(session.Items[1].Entry);
        Assert.Equal(@"M:\music\x\04.flac", session.Items[1].Title);
    }
}
