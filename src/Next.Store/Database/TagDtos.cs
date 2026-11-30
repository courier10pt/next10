using Next.Tracks;

namespace Next.Store.Database;

#pragma warning disable IDE1006 // property names match the database columns

public sealed class TagCategoryDto
{
    public long id { get; set; }
    public string name { get; set; } = "";
    public bool exclusive { get; set; }
    public List<TagValueDto> values { get; set; } = [];

    public TagCategory ToTagCategory()
    {
        var category = new TagCategory((int)id, name, exclusive);
        category.InitTags(values.Select(v => new Tag((int)v.id, category, v.value)));
        return category;
    }
}

public sealed class TagValueDto
{
    public long id { get; set; }
    public long category_id { get; set; }
    public string value { get; set; } = "";
}

public sealed class TrackFileTagDto
{
    public long trackfile_id { get; set; }
    public long tag_value_id { get; set; }
}

public sealed class FollowUpDto
{
    public long from_id { get; set; }
    public long to_id { get; set; }
    public long? rating { get; set; }
    public string? remark { get; set; }

    public static FollowUpDto From(FollowUp followUp) => new()
    {
        from_id = followUp.From.DatabaseId,
        to_id = followUp.To.DatabaseId,
        rating = (long)followUp.Rating,
        remark = followUp.Remark,
    };

    public FollowUpRating Rating =>
        rating is long r && Enum.IsDefined(typeof(FollowUpRating), (int)r) ? (FollowUpRating)(int)r : FollowUpRating.TryIt;
}
