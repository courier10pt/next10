namespace Next.Tracks;

public static class TrackFilePropertiesEqualExtension
{
    public static bool PropertiesEqual(this IBaseTrackFile @this, IBaseTrackFile that, bool ignoreComment = false) =>
        @this.Artist == that.Artist
        && @this.Title == that.Title
        && @this.ReleaseTitle == that.ReleaseTitle
        && @this.ReleaseTrackId == that.ReleaseTrackId
        && @this.BPM == that.BPM
        && (ignoreComment || @this.Comment == that.Comment)
        && @this.Key == that.Key
        && Equals(@this.OpenKeyCode, that.OpenKeyCode)
        && @this.Ranking == that.Ranking
        && @this.ImportDate == that.ImportDate;
}
