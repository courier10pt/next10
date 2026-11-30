using Next.Store.TrackFiles;
using Next.Tonality;
using Next.Tracks;

namespace Next.Tests.Store;

public class TrackFileCollectionTests
{
    private sealed class FakeStore : ITrackFileStore, ITrackFileTagStore, IFollowUpStore
    {
        private int nextId = 1;
        public string? FailOnPath { get; set; }
        public List<string> Updated { get; } = [];

        public int Insert(TrackFile trackFile) =>
            trackFile.Path == FailOnPath ? throw new IOException("disk full") : nextId++;

        public void Update(TrackFile trackFile)
        {
            if (trackFile.Path == FailOnPath) throw new IOException("disk full");
            Updated.Add(trackFile.Path);
        }

        public void Delete(TrackFile trackFile) { }
        public void AddTrackFileTag(TrackFile trackFile, Tag tag) { }
        public void RemoveTrackFileTag(TrackFile trackFile, Tag tag) { }
        public void Insert(FollowUp followUp) { }
        public void Update(FollowUp followUp) { }
        public void Delete(FollowUp followUp) { }
    }

    private static TrackFile Track(string path, double bpm = 120) =>
        new(path, "Artist", "Title", null, null, bpm, new OpenKeyCode("8m").ToDMKey());

    private static (TrackFileCollection, FakeStore) Create()
    {
        var store = new FakeStore();
        return (new TrackFileCollection(store, store, new FollowUpCollection(store)), store);
    }

    [Fact]
    public void FailedBatchLeavesCollectionUnchanged()
    {
        var (collection, store) = Create();
        var existing = Track(@"M:\a.flac");
        collection.Upsert(existing);

        store.FailOnPath = @"M:\c.flac";
        var added = Track(@"M:\b.flac");
        Assert.Throws<IOException>(() => collection.UpsertMany([Track(@"M:\a.flac", bpm: 130), added, Track(@"M:\c.flac")]));

        Assert.Single(collection);
        Assert.Equal(120, existing.BPM);
        Assert.Equal(-1, added.DatabaseId);
        Assert.Null(collection.GetByPath(added.Path));
    }

    [Fact]
    public void DuplicatePathsInABatchAreSkipped()
    {
        var (collection, _) = Create();
        var summary = collection.UpsertMany([Track(@"M:\a.flac"), Track(@"M:\a.flac", bpm: 130)]);

        Assert.Equal(new UpsertSummary(1, 0, 0, 1), summary);
        Assert.Equal(120, collection.GetByPath(@"M:\a.flac")!.BPM);
    }

    [Fact]
    public void UpdatesKeepTheTrackInstance()
    {
        var (collection, store) = Create();
        var existing = Track(@"M:\a.flac");
        collection.Upsert(existing);

        Assert.Equal(UpsertOutcome.Updated, collection.Upsert(Track(@"M:\a.flac", bpm: 130)));

        Assert.Same(existing, collection.GetByPath(@"M:\a.flac"));
        Assert.Equal(130, existing.BPM);
        Assert.Equal([@"M:\a.flac"], store.Updated);
    }
}
