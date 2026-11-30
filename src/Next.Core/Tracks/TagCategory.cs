namespace Next.Tracks;

public sealed class TagCategory : IEquatable<TagCategory>, IComparable<TagCategory>
{
    private readonly SortedSet<Tag> tags = new();

    public TagCategory(int id, string name, bool isExclusive)
    {
        Id = id;
        Name = name;
        IsExclusive = isExclusive;
    }

    public int Id { get; }
    public string Name { get; internal set; }

    /// <summary>When true, a track can have at most one tag of this category.</summary>
    public bool IsExclusive { get; internal set; }

    public IReadOnlyCollection<Tag> Tags => tags;

    public IEnumerable<string> Values => tags.Select(t => t.Value);

    public bool HasValue(string value) => tags.Any(t => t.Value == value);

    public void InitTags(IEnumerable<Tag> initialTags)
    {
        foreach (var tag in initialTags)
            AddTag(tag);
    }

    public bool AddTag(Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (!tag.Category.Equals(this))
            throw new ArgumentException($"Tag {tag.Value} is from a different category", nameof(tag));
        return tags.Add(tag);
    }

    internal bool RemoveTag(Tag tag) => tags.Remove(tag);

    // Tag ordering depends on the value; re-insert after renaming.
    internal void Reorder(Tag tag, Action rename)
    {
        tags.Remove(tag);
        rename();
        tags.Add(tag);
    }

    public bool Equals(TagCategory? other) => other is not null && Id == other.Id;

    public override bool Equals(object? obj) => Equals(obj as TagCategory);

    public override int GetHashCode() => Id;

    public int CompareTo(TagCategory? other) => other is null ? 1 : string.CompareOrdinal(Name, other.Name);

    public static bool operator ==(TagCategory? a, TagCategory? b) => a is null ? b is null : a.Equals(b);

    public static bool operator !=(TagCategory? a, TagCategory? b) => !(a == b);

    public override string ToString() => Name;
}
