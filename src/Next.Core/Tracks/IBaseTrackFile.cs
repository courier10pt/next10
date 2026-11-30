using Next.Tonality;

namespace Next.Tracks;

public interface IBaseTrackFile
{
    string Path { get; }
    string Title { get; }
    string Artist { get; }
    string? ReleaseTitle { get; }
    string? ReleaseTrackId { get; }
    double BPM { get; }
    string? Comment { get; }
    DateTime? ImportDate { get; }
    DMKey? Key { get; }
    OpenKeyCode? OpenKeyCode { get; }
    Ranking Ranking { get; }
}
