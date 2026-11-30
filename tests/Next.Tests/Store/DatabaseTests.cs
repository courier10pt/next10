using Next.Store.Database;
using Next.Store.TrackFiles;
using Next.Traktor.Nml;
using Next.Tracks;

namespace Next.Tests.Store;

public sealed class DatabaseTests : IDisposable
{
    private readonly TempDirectory temp = new();
    private readonly Db db;
    private readonly DbStores stores;
    private readonly List<TrackFile> mini;

    public DatabaseTests()
    {
        db = Db.Open(temp.File(Db.DefaultFileName));
        stores = new DbStores(db);
        mini = CollectionReader.Read(TestFiles.MiniCollection)
            .Where(r => r.Status == EntryReadStatus.Ok)
            .Select(r => r.Entry!.ToTrackFile())
            .ToList();
    }

    public void Dispose()
    {
        db.Dispose();
        temp.Dispose();
    }

    private TrackFile Track(string title) => mini.First(t => t.Title == title);

    [Fact]
    public void CreatesSchema()
    {
        var tables = db.Run((c, t) => Dapper.SqlMapper.Query<string>(c,
            "select name from sqlite_schema where type = 'table' and name not like 'sqlite_%' order by 1", transaction: t).ToList());
        Assert.Equal(["tag_category", "tag_value", "trackfile_followups", "trackfile_tags", "trackfiles"], tables);
    }

    [Fact]
    public void TrackFileRoundTrips()
    {
        var source = Track("Another Day");
        source.Ranking = new Ranking(4);
        source.UpdateComment("nice", new DateTime(2023, 6, 14, 8, 1, 25, 907));

        var id = stores.TrackFiles.Insert(TrackFileDto.From(source));
        var retrieved = stores.TrackFiles.Get(id)!.ToTrackFile();

        Assert.True(source.PropertiesEqual(retrieved));
        Assert.Equal(source.CommentDateModified, retrieved.CommentDateModified);
        Assert.Equal(source.N100Key, retrieved.N100Key);
        Assert.Equal(id, retrieved.DatabaseId);
    }

    [Fact]
    public void UpdatesAndDeletesTrackFile()
    {
        var id = stores.TrackFiles.Insert(TrackFileDto.From(Track("Another Day")));
        var after = Track("Ador Tracers");
        after.DatabaseId = id;
        after.Ranking = new Ranking(5);
        stores.TrackFiles.Update(TrackFileDto.From(after));

        Assert.True(after.PropertiesEqual(stores.TrackFiles.Get(id)!.ToTrackFile()));

        stores.TrackFiles.Delete(id);
        Assert.Null(stores.TrackFiles.Get(id));
    }

    [Fact]
    public void ReadsLegacyDateFormats()
    {
        db.Run((c, t) => Dapper.SqlMapper.Execute(c, """
            insert into trackfiles (filepath, artist, title, bpm, rootnote, dm_tonality, importdate, comment, comment_datemodified, ranking)
            values ('M:\x.flac', 'a', 't', 120.5, 1, 'd', '2014-05-01 00:00:00', '-', '2023-06-14 08:01:25.9078743', 3)
            """, transaction: t));

        var track = stores.TrackFiles.Get(@"M:\x.flac")!.ToTrackFile();

        Assert.Equal(new DateTime(2014, 5, 1), track.ImportDate);
        Assert.Equal(new DateTime(2023, 6, 14, 8, 1, 25).AddTicks(9078743), track.CommentDateModified);
        Assert.Equal("8d", track.OpenKeyCode?.Code);
        Assert.Equal(3, track.Ranking.Value);
    }

    [Fact]
    public void DatesAreWrittenInLegacyFormat()
    {
        Assert.Equal("2014-05-01 00:00:00", DbDates.ToDb(new DateTime(2014, 5, 1)));
        Assert.Equal("2023-06-14 08:01:25.9078743", DbDates.ToDb(new DateTime(2023, 6, 14, 8, 1, 25).AddTicks(9078743)));
    }

    [Fact]
    public void TagCategoriesAndValues()
    {
        var styleId = stores.Tags.InsertCategory("Style", exclusive: false);
        var randomId = stores.Tags.InsertCategory("Random", exclusive: true);
        var houseId = stores.Tags.InsertValue(styleId, "House");
        stores.Tags.InsertValue(styleId, "Techno");
        stores.Tags.InsertValue(randomId, "Quirky");

        stores.Tags.UpdateCategory(styleId, "Style123", exclusive: true);
        var style = stores.Tags.GetCategory(styleId)!;
        Assert.Equal("Style123", style.name);
        Assert.True(style.exclusive);

        stores.Tags.UpdateValue(houseId, randomId, "BoogieWoogie");
        var value = stores.Tags.GetValue(houseId)!;
        Assert.Equal(randomId, value.category_id);
        Assert.Equal("BoogieWoogie", value.value);

        var all = stores.Tags.GetAllCategoriesWithValues();
        Assert.Equal(["Techno"], all.Single(c => c.id == styleId).values.Select(v => v.value));
        Assert.Equal(["BoogieWoogie", "Quirky"], all.Single(c => c.id == randomId).values.Select(v => v.value).Order());

        stores.Tags.DeleteCategory(randomId);
        Assert.Null(stores.Tags.GetCategory(randomId));
        Assert.Null(stores.Tags.GetValue(houseId)); // cascades
    }

    [Fact]
    public void TrackFileTagsAndFollowUps()
    {
        var fromId = stores.TrackFiles.Insert(TrackFileDto.From(Track("Ador Tracers")));
        var toId = stores.TrackFiles.Insert(TrackFileDto.From(Track("A Shell of Speed")));
        var tagId = stores.Tags.InsertValue(stores.Tags.InsertCategory("Style", false), "House");

        stores.TrackFileTags.Insert(fromId, tagId);
        Assert.NotNull(stores.TrackFileTags.Get(fromId, tagId));
        stores.TrackFileTags.Delete(fromId, tagId);
        Assert.Null(stores.TrackFileTags.Get(fromId, tagId));

        stores.FollowUps.Insert(new FollowUpDto { from_id = fromId, to_id = toId, rating = (int)FollowUpRating.Ok, remark = "doorbeuken" });
        var followUp = Assert.Single(stores.FollowUps.Get(fromId));
        Assert.Equal(FollowUpRating.Ok, followUp.Rating);
        Assert.Equal("doorbeuken", followUp.remark);

        stores.TrackFiles.Delete(toId);
        Assert.Empty(stores.FollowUps.Get(fromId)); // cascades
    }

    [Fact]
    public void DataContextLoadsTagsAndFollowUps()
    {
        var tracks = new TrackFileCollection(stores, stores, new FollowUpCollection(stores));
        tracks.UpsertMany(mini);
        var tags = new TagCollection([], stores);
        var style = tags.AddCategory("Style", isExclusive: true);
        var house = tags.CreateTag(style, "House");
        var techno = tags.CreateTag(style, "Techno");
        var from = tracks.GetByPath(Track("Ador Tracers").Path)!;
        var to = tracks.GetByPath(Track("A Shell of Speed").Path)!;
        tracks.AddTag(from, house);
        tracks.AddTag(from, techno); // exclusive: replaces House
        tracks.FollowUps.Add(new FollowUp(from, to, FollowUpRating.Good, "yes"));
        db.Dispose();

        using var context = TrackFileDataContext.Load(temp.File(Db.DefaultFileName));

        var loaded = context.TrackFiles.GetByPath(from.Path)!;
        Assert.Equal(mini.Count, context.TrackFiles.Count);
        Assert.Equal(["Style:Techno"], loaded.Tags.Select(t => t.ToString()));
        var followUp = Assert.Single(loaded.FollowUps);
        Assert.Equal(to.Path, followUp.To.Path);
        Assert.Equal(FollowUpRating.Good, followUp.Rating);
    }
}
