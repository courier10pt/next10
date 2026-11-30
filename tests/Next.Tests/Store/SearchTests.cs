using Next.Store.Database;
using Next.Store.Search;
using Next.Store.TrackFiles;
using Next.Traktor.Import;

namespace Next.Tests.Store;

public class FtsQueryTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("- * \"")]
    public void NothingSearchable(string? input) => Assert.Null(FtsQuery.Build(input));

    [Fact]
    public void WordsBecomePrefixTermsOverDefaultColumns() => Assert.Equal(
        $"{FtsQuery.DefaultColumns} : \"dead\"* AND {FtsQuery.DefaultColumns} : \"tv\"*",
        FtsQuery.Build("dead tv"));

    [Fact]
    public void FieldsAndPhrases() => Assert.Equal(
        "artist : \"4 hero\" AND key : \"8m\"*",
        FtsQuery.Build("artist:\"4 hero\" key:8m"));

    [Fact]
    public void UnknownFieldIsPlainText() => Assert.Equal(
        $"{FtsQuery.DefaultColumns} : \"foo:bar\"*",
        FtsQuery.Build("foo:bar"));

    [Fact]
    public void StrayQuoteStartsAPhrase() => Assert.Equal(
        $"{FtsQuery.DefaultColumns} : \"a\"* AND {FtsQuery.DefaultColumns} : \"b\"",
        FtsQuery.Build("a\"b"));
}

public sealed class TrackSearchTests : IDisposable
{
    private readonly TempDirectory temp = new();
    private readonly TrackFileDataContext context;

    public TrackSearchTests()
    {
        context = TrackFileDataContext.Load(temp.File(Db.DefaultFileName));
        new CollectionImporter(context).Import(TestFiles.MiniCollection);
    }

    public void Dispose()
    {
        context.Dispose();
        temp.Dispose();
    }

    [Fact]
    public void FindsByArtistAndTitlePrefixes()
    {
        var results = context.Search("abdul shell");
        Assert.Equal("A Shell of Speed", results.First().Title);
        Assert.All(results, t => Assert.Contains("Abdulla", t.Artist));
    }

    [Fact]
    public void FindsByKeyAndIgnoresDiacriticsAndCase()
    {
        Assert.Contains(context.Search("key:8m"), t => t.Title == "Another Day");
        Assert.NotEmpty(context.Search("ABDULLA"));
    }

    [Fact]
    public void PathIsOnlySearchedExplicitly()
    {
        Assert.Empty(context.Search("flac"));
        Assert.Equal(context.TrackFiles.Count, context.Search("path:flac", 1000).Count);
    }

    [Fact]
    public void EmptyQueryReturnsNewestImports()
    {
        var results = context.Search("", 5);
        Assert.Equal(5, results.Count);
        Assert.Equal(context.TrackFiles.Max(t => t.ImportDate), results[0].ImportDate);
    }

    [Fact]
    public void IndexFollowsTagChanges()
    {
        var track = context.TrackFiles.First();
        var tag = context.Tags.CreateTag(context.Tags.AddCategory("Mood", false), "Deepness");
        context.TrackFiles.AddTag(track, tag);

        Assert.Equal([track], context.Search("tag:deepness"));
    }

    [Fact]
    public void MalformedInputDoesNotThrow()
    {
        foreach (var input in new[] { "\"", "AND", "OR NOT", "a:b:c", "(", "*", "NEAR(", "^x" })
            _ = context.Search(input);
    }
}
