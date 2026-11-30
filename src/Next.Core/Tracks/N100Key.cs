using Next.Tonality;

namespace Next.Tracks;

/// <summary>
/// The N100 key is the key a track would have when its tempo is normalized to 100 BPM
/// (pitching changes the key along with the tempo).
/// </summary>
public static class N100Key
{
    public const double NormBPM = 100.0;

    public static DMPitchedKey? DeriveN100Key(this IBaseTrackFile track) => Derive(track.Key, track.BPM);

    public static DMPitchedKey? Derive(DMKey? key, double bpm)
    {
        if (key is null || bpm <= 0) return null;
        return DMPitchedKey.Create(key, NormBPM / bpm);
    }
}
