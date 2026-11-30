namespace Next.Tracks;

public class FollowUpCollection
{
    private readonly Dictionary<TrackFile, SortedSet<FollowUp>> followUpsPerTrack = new();
    private readonly IFollowUpStore store;

    public FollowUpCollection(IFollowUpStore store)
    {
        this.store = store;
    }

    public int Count => followUpsPerTrack.Values.Sum(s => s.Count);

    /// <param name="seed">True when loading existing follow-ups, which must not be persisted again.</param>
    public void Add(FollowUp followUp, bool seed = false)
    {
        if (!followUpsPerTrack.TryGetValue(followUp.From, out var set))
            followUpsPerTrack[followUp.From] = set = new SortedSet<FollowUp>();

        if (!set.Add(followUp))
            throw new InvalidOperationException("Follow-up already exists");

        if (!seed)
            store.Insert(followUp);

        followUp.From.AddFollowUp(followUp);
    }

    public bool Update(FollowUp followUp)
    {
        var existing = Get(followUp.From, followUp.To);
        if (existing is null)
            return false;

        existing.Update(followUp.Rating, followUp.Remark);
        store.Update(existing);
        return true;
    }

    public bool Remove(FollowUp followUp)
    {
        var existing = Get(followUp.From, followUp.To);
        if (existing is null)
            return false;

        followUpsPerTrack[followUp.From].Remove(existing);
        store.Delete(existing);
        followUp.From.RemoveFollowUp(existing);
        return true;
    }

    public void Upsert(FollowUp followUp)
    {
        if (!Update(followUp))
            Add(followUp);
    }

    public IReadOnlyList<FollowUp> GetFollowUps(TrackFile from) =>
        followUpsPerTrack.TryGetValue(from, out var set) ? set.ToList() : [];

    public FollowUp? Get(TrackFile from, TrackFile to) =>
        followUpsPerTrack.TryGetValue(from, out var set) ? set.FirstOrDefault(fu => fu.To.Equals(to)) : null;

    /// <summary>Clears the in-memory state only; the store is left untouched.</summary>
    public void Clear() => followUpsPerTrack.Clear();
}
