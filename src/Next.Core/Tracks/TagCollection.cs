namespace Next.Tracks;

public class TagCollection
{
    private readonly ITagStore store;
    private readonly HashSet<TagCategory> categories;
    private readonly Dictionary<int, Tag> tagsById;

    public TagCollection(IEnumerable<TagCategory> categories, ITagStore store)
    {
        this.categories = new HashSet<TagCategory>(categories);
        tagsById = this.categories.SelectMany(c => c.Tags).ToDictionary(t => t.Id);
        this.store = store;
    }

    public IEnumerable<TagCategory> Categories => categories.OrderBy(c => c);

    public bool HasCategory(string name) =>
        categories.Any(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public TagCategory AddCategory(string name, bool isExclusive)
    {
        if (HasCategory(name))
            throw new ArgumentException($"A category named `{name}` already exists", nameof(name));

        var category = store.CreateCategory(name, isExclusive);
        categories.Add(category);
        return category;
    }

    public void UpdateCategory(TagCategory category, string newName, bool newIsExclusive)
    {
        if (categories.Any(c => !c.Equals(category) && c.Name.Equals(newName, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"A category named `{newName}` already exists", nameof(newName));

        category.Name = newName;
        category.IsExclusive = newIsExclusive;
        store.UpdateCategory(category);
    }

    public void RemoveCategory(TagCategory category)
    {
        categories.Remove(category);
        foreach (var tag in category.Tags)
            tagsById.Remove(tag.Id);
        store.DeleteCategory(category);
    }

    public Tag CreateTag(TagCategory category, string value)
    {
        if (category.HasValue(value))
            throw new ArgumentException($"Category `{category.Name}` already contains value `{value}`", nameof(value));

        var tag = store.CreateTag(category, value);
        category.AddTag(tag);
        tagsById.Add(tag.Id, tag);
        return tag;
    }

    public void Rename(Tag tag, string newValue)
    {
        if (tag.Category.Tags.Any(t => !t.Equals(tag) && t.Value.Equals(newValue, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Category `{tag.CategoryName}` already has a tag with value `{newValue}`", nameof(newValue));

        tag.Category.Reorder(tag, () => tag.Value = newValue);
        store.UpdateTag(tag);
    }

    public void Remove(Tag tag)
    {
        tag.Category.RemoveTag(tag);
        tagsById.Remove(tag.Id);
        store.DeleteTag(tag);
    }

    public Tag? GetById(int id) => tagsById.GetValueOrDefault(id);
}
