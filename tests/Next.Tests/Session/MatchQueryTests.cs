using Next.Session;
using Next.Store.Database;
using Next.Store.TrackFiles;
using Next.Tonality;
using Next.Traktor.Import;

namespace Next.Tests.Session;

public sealed class MatchQueryTests : IDisposable
{
    private readonly TempDirectory temp = new();
    private readonly TrackFileDataContext context;
    private readonly SessionDataContext sessionContext;

    public MatchQueryTests()
    {
        context = TrackFileDataContext.Load(temp.File(Db.DefaultFileName));
        new CollectionImporter(context).Import(TestFiles.MiniCollection);
        sessionContext = new SessionDataContext(context.TrackFiles);
    }

    public void Dispose()
    {
        sessionContext.Dispose();
        context.Dispose();
        temp.Dispose();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MatchesCompatibleKeysExcludingPlayedTracks(bool n100)
    {
        var master = context.TrackFiles.Single(t => t.Title == "Another Day");
        var session = new CruiseSession(master) { N100 = n100 };

        var matches = MatchQuery.CreateDefault().Execute(sessionContext, new MatchCriteria(session));

        Assert.DoesNotContain(matches, m => m.MatchTrack == master);
        Assert.Equal(matches.OrderByDescending(m => m.Score).Select(m => m.Score), matches.Select(m => m.Score));
        if (!n100)
        {
            var compatible = master.Key!.GetCompatibleKeys().ToHashSet();
            Assert.NotEmpty(matches);
            Assert.All(matches, m => Assert.Contains(m.MatchTrack.Key!, compatible));
        }
    }

    [Fact]
    public void TagsCriteriaNarrowsMatches()
    {
        var master = context.TrackFiles.Single(t => t.Title == "Another Day");
        var session = new CruiseSession(master);
        var all = MatchQuery.CreateDefault().Execute(sessionContext, new MatchCriteria(session));
        var tagged = all.First().MatchTrack;
        context.TrackFiles.AddTag(tagged, context.Tags.CreateTag(context.Tags.AddCategory("Style", false), "Broken"));

        var matches = MatchQuery.CreateDefault().Execute(sessionContext, new MatchCriteria(session, new TagsCriteria(["style:broken"], [])));

        Assert.Equal(tagged, Assert.Single(matches).MatchTrack);
    }

    [Theory]
    [InlineData("1d", "1m", CircleOfFifthsDelta.TonalityToggle)]
    [InlineData("1m", "1d", CircleOfFifthsDelta.TonalityToggle)]
    [InlineData("1d", "2d", CircleOfFifthsDelta.Plus7)]
    [InlineData("2d", "1d", CircleOfFifthsDelta.Minus7)]
    [InlineData("1d", "2m", CircleOfFifthsDelta.TonalityToggleNeighbor)]
    [InlineData("1d", "1d", CircleOfFifthsDelta.Equal)]
    public void ClassifiesCircleOfFifthsDelta(string from, string to, CircleOfFifthsDelta expected) =>
        Assert.Equal(expected, SessionTrackMatch.CalculateCircleOfFifthsDelta(
            DMFloatKey.FromDMKey(new OpenKeyCode(from).ToDMKey()),
            DMFloatKey.FromDMKey(new OpenKeyCode(to).ToDMKey())));
}
