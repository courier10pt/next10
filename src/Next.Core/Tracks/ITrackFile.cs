using Next.Tonality;

namespace Next.Tracks;

public interface ITrackFile : IBaseTrackFile
{
    int DatabaseId { get; }
    DMFloatKey? N100Key { get; }
    IReadOnlyCollection<Tag> Tags { get; }
    IReadOnlyCollection<FollowUp> FollowUps { get; }
    bool HasTag(Tag tag);
    bool HasFollowUp(FollowUp followUp);
}
