using Next.Paths;
using Next.Tracks;

namespace Next.App.ViewModels;

/// <summary>A track in a list or grid.</summary>
public sealed class TrackRowViewModel(TrackFile track, IPathResolver resolver)
{
    private readonly Lazy<bool> fileExists = new(() => resolver.Exists(track.Path));

    public TrackFile Track { get; } = track;
    public string Artist => Track.Artist;
    public string Title => Track.Title;
    public string Release => Track.ReleaseTitle ?? "";
    public int TrackNumber => int.TryParse(Track.ReleaseTrackId, out var n) ? n : 0;
    public string TrackNumberText => Track.ReleaseTrackId ?? "";
    public double Bpm => Track.BPM;
    public string BpmText => Format.Bpm(Track.BPM);
    public string KeySort => Track.OpenKeyCode?.ToString() ?? "";
    public string KeyText => Track.OpenKeyCode?.Code ?? "";
    public int Ranking => Track.Ranking.Value ?? -1;
    public string Stars => Format.Stars(Track.Ranking);
    public DateTime ImportDate => Track.ImportDate ?? DateTime.MinValue;
    public string ImportDateText => Format.Date(Track.ImportDate);
    public bool FileExists => fileExists.Value;
    public string FileStatus => FileExists ? "" : "⚠";
}
