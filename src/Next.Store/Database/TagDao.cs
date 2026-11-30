using Dapper;

namespace Next.Store.Database;

public sealed class TagDao(Db db)
{
    public TagCategoryDto? GetCategory(int id) =>
        db.Run((c, t) => c.QueryFirstOrDefault<TagCategoryDto>("select id, name, exclusive from tag_category where id = @id", new { id }, t));

    public int InsertCategory(string name, bool exclusive) => db.Run((c, t) => c.ExecuteScalar<int>(
        "insert into tag_category (name, exclusive) values (@name, @exclusive) returning id",
        new { name, exclusive = exclusive ? 1 : 0 }, t));

    public void UpdateCategory(int id, string name, bool exclusive) => db.Run((c, t) => c.Execute(
        "update tag_category set name = @name, exclusive = @exclusive where id = @id",
        new { id, name, exclusive = exclusive ? 1 : 0 }, t));

    public void DeleteCategory(int id) =>
        db.Run((c, t) => c.Execute("delete from tag_category where id = @id", new { id }, t));

    public int InsertValue(int categoryId, string value) => db.Run((c, t) => c.ExecuteScalar<int>(
        "insert into tag_value (category_id, value) values (@categoryId, @value) returning id",
        new { categoryId, value }, t));

    public TagValueDto? GetValue(int id) =>
        db.Run((c, t) => c.QueryFirstOrDefault<TagValueDto>("select * from tag_value where id = @id", new { id }, t));

    public void UpdateValue(int id, int categoryId, string value) => db.Run((c, t) => c.Execute(
        "update tag_value set category_id = @categoryId, value = @value where id = @id",
        new { id, categoryId, value }, t));

    public void DeleteValue(int id) =>
        db.Run((c, t) => c.Execute("delete from tag_value where id = @id", new { id }, t));

    public List<TagCategoryDto> GetAllCategoriesWithValues()
    {
        var categories = db.Run((c, t) => c.Query<TagCategoryDto>(
            "select id, name, exclusive from tag_category", transaction: t).ToList());
        var values = db.Run((c, t) => c.Query<TagValueDto>(
            "select id, category_id, value from tag_value", transaction: t).ToLookup(v => v.category_id));

        foreach (var category in categories)
            category.values = values[category.id].ToList();

        return categories;
    }

    public void Truncate() => db.Run((c, t) => c.Execute("delete from tag_category", transaction: t));
}

public sealed class TrackFileTagDao(Db db)
{
    public List<TrackFileTagDto> GetAll() =>
        db.Run((c, t) => c.Query<TrackFileTagDto>("select trackfile_id, tag_value_id from trackfile_tags", transaction: t).ToList());

    public List<TrackFileTagDto> GetTagsFor(int trackfileId) => db.Run((c, t) => c.Query<TrackFileTagDto>(
        "select trackfile_id, tag_value_id from trackfile_tags where trackfile_id = @trackfileId",
        new { trackfileId }, t).ToList());

    public TrackFileTagDto? Get(int trackfileId, int tagValueId) => db.Run((c, t) => c.QueryFirstOrDefault<TrackFileTagDto>(
        "select trackfile_id, tag_value_id from trackfile_tags where trackfile_id = @trackfileId and tag_value_id = @tagValueId",
        new { trackfileId, tagValueId }, t));

    public void Insert(int trackfileId, int tagValueId) => db.Run((c, t) => c.Execute(
        "insert or ignore into trackfile_tags (trackfile_id, tag_value_id) values (@trackfileId, @tagValueId)",
        new { trackfileId, tagValueId }, t));

    public void Delete(int trackfileId, int tagValueId) => db.Run((c, t) => c.Execute(
        "delete from trackfile_tags where trackfile_id = @trackfileId and tag_value_id = @tagValueId",
        new { trackfileId, tagValueId }, t));

    public void Truncate() => db.Run((c, t) => c.Execute("delete from trackfile_tags", transaction: t));
}

public sealed class FollowUpDao(Db db)
{
    public List<FollowUpDto> GetAll() =>
        db.Run((c, t) => c.Query<FollowUpDto>("select * from trackfile_followups", transaction: t).ToList());

    public List<FollowUpDto> Get(int fromId) => db.Run((c, t) => c.Query<FollowUpDto>(
        "select * from trackfile_followups where from_id = @fromId", new { fromId }, t).ToList());

    public void Insert(FollowUpDto dto) => db.Run((c, t) => c.Execute("""
        insert into trackfile_followups (from_id, to_id, rating, remark)
        values (@from_id, @to_id, @rating, @remark)
        """, dto, t));

    public void Update(FollowUpDto dto) => db.Run((c, t) => c.Execute("""
        update trackfile_followups set rating = @rating, remark = @remark
        where from_id = @from_id and to_id = @to_id
        """, dto, t));

    public void Delete(FollowUpDto dto) => db.Run((c, t) => c.Execute(
        "delete from trackfile_followups where from_id = @from_id and to_id = @to_id", dto, t));

    public void Truncate() => db.Run((c, t) => c.Execute("delete from trackfile_followups", transaction: t));
}
