namespace Next.Tracks;

public interface ITrackFileStore
{
    int Insert(TrackFile trackFile);
    void Update(TrackFile trackFile);
    void Delete(TrackFile trackFile);

    /// <summary>Runs <paramref name="action"/> as a single unit of work (e.g. a database transaction).</summary>
    void InBatch(Action action) => action();
}

public interface ITagStore
{
    TagCategory CreateCategory(string categoryName, bool isExclusive);
    void DeleteCategory(TagCategory category);
    void UpdateCategory(TagCategory category);

    Tag CreateTag(TagCategory category, string value);
    void DeleteTag(Tag tag);
    void UpdateTag(Tag tag);
}

public interface ITrackFileTagStore
{
    void AddTrackFileTag(TrackFile trackFile, Tag tag);
    void RemoveTrackFileTag(TrackFile trackFile, Tag tag);
}

public interface IFollowUpStore
{
    void Insert(FollowUp followUp);
    void Update(FollowUp followUp);
    void Delete(FollowUp followUp);
}
