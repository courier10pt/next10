namespace Next.Tracks;

public class TagSelection
{
    public TagSelection(TagCategory category, string? selectedValue = null)
    {
        if (selectedValue is not null && !category.HasValue(selectedValue))
            throw new ArgumentException($"`{selectedValue}` is not a value in the category `{category.Name}`", nameof(selectedValue));

        Category = category;
        SelectedValue = selectedValue;
    }

    public TagCategory Category { get; }
    public string? SelectedValue { get; set; }
    public IEnumerable<string> CategoryValues => Category.Values;
    public Tag? SelectedTag => Category.Tags.FirstOrDefault(t => t.Value == SelectedValue);
}
