using Next.Tracks;

namespace Next.Store.Database;

/// <summary>Bridges the domain store interfaces to the DAOs.</summary>
public sealed class DbStores(Db db) : ITrackFileStore, ITagStore, ITrackFileTagStore, IFollowUpStore
{
    public Db Db { get; } = db;
    public TrackFileDao TrackFiles { get; } = new(db);
    public TagDao Tags { get; } = new(db);
    public TrackFileTagDao TrackFileTags { get; } = new(db);
    public FollowUpDao FollowUps { get; } = new(db);

    int ITrackFileStore.Insert(TrackFile trackFile) => TrackFiles.Insert(TrackFileDto.From(trackFile));
    void ITrackFileStore.Update(TrackFile trackFile) => TrackFiles.Update(TrackFileDto.From(trackFile));
    void ITrackFileStore.Delete(TrackFile trackFile) => TrackFiles.Delete(trackFile.DatabaseId);
    void ITrackFileStore.InBatch(Action action) => Db.InTransaction(action);

    TagCategory ITagStore.CreateCategory(string categoryName, bool isExclusive) =>
        new(Tags.InsertCategory(categoryName, isExclusive), categoryName, isExclusive);
    void ITagStore.UpdateCategory(TagCategory category) => Tags.UpdateCategory(category.Id, category.Name, category.IsExclusive);
    void ITagStore.DeleteCategory(TagCategory category) => Tags.DeleteCategory(category.Id);
    Tag ITagStore.CreateTag(TagCategory category, string value) => new(Tags.InsertValue(category.Id, value), category, value);
    void ITagStore.UpdateTag(Tag tag) => Tags.UpdateValue(tag.Id, tag.Category.Id, tag.Value);
    void ITagStore.DeleteTag(Tag tag) => Tags.DeleteValue(tag.Id);

    void ITrackFileTagStore.AddTrackFileTag(TrackFile trackFile, Tag tag) => TrackFileTags.Insert(trackFile.DatabaseId, tag.Id);
    void ITrackFileTagStore.RemoveTrackFileTag(TrackFile trackFile, Tag tag) => TrackFileTags.Delete(trackFile.DatabaseId, tag.Id);

    void IFollowUpStore.Insert(FollowUp followUp) => FollowUps.Insert(FollowUpDto.From(followUp));
    void IFollowUpStore.Update(FollowUp followUp) => FollowUps.Update(FollowUpDto.From(followUp));
    void IFollowUpStore.Delete(FollowUp followUp) => FollowUps.Delete(FollowUpDto.From(followUp));

    public void Truncate() => Db.InTransaction(() =>
    {
        FollowUps.Truncate();
        TrackFileTags.Truncate();
        Tags.Truncate();
        TrackFiles.Truncate();
    });
}
