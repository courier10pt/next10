namespace Next.Tracks;

public sealed class Tag : IEquatable<Tag>, IComparable<Tag>
{
    public Tag(int id, TagCategory category, string value)
    {
        Id = id;
        Category = category;
        Value = value ?? string.Empty;
    }

    public int Id { get; }
    public TagCategory Category { get; }
    public string CategoryName => Category.Name;
    public string Value { get; internal set; }

    public int CompareTo(Tag? other)
    {
        if (other is null) return 1;
        var c = string.CompareOrdinal(CategoryName, other.CategoryName);
        if (c != 0) return c;
        c = string.CompareOrdinal(Value, other.Value);
        return c != 0 ? c : Id.CompareTo(other.Id);
    }

    public bool Equals(Tag? other) => other is not null && Id == other.Id;

    public override bool Equals(object? obj) => Equals(obj as Tag);

    public override int GetHashCode() => Id;

    public override string ToString() => $"{CategoryName}:{Value}";
}
