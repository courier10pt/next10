using Next.Modulo;
using Next.Tonality;
using Next.Tracks;

namespace Next.Session;

public enum CircleOfFifthsDelta { Equal, TonalityToggle, Plus7, Minus7, TonalityToggleNeighbor, Unknown }

/// <summary>A candidate track to play after the session's master track.</summary>
public abstract class SessionTrackMatch
{
    protected SessionTrackMatch(CruiseSession session, TrackFile matchTrack, Func<SessionTrackMatch, double> calculateScore)
    {
        var master = session.MasterTrack ?? throw new ArgumentException("The session has no master track", nameof(session));

        Session = session;
        MatchTrack = matchTrack;

        if (master.N100PhasePerCent is { } masterPhase && matchTrack.N100PhasePerCent is { } matchPhase)
            SemitoneOffset = masterPhase.GetOffsetTo(matchPhase);

        CircleOfFifthsDelta = CalculateCircleOfFifthsDelta(GetKey(master), GetKey(matchTrack));
        TempoFactor = matchTrack.BPM / session.BPM;
        PlayedBefore = session.PlaylistContains(matchTrack);
        Score = calculateScore(this);
    }

    public CruiseSession Session { get; }
    public TrackFile MatchTrack { get; }
    public double TargetBPM => Session.BPM;
    public CentimeOffset? SemitoneOffset { get; }
    public CircleOfFifthsDelta CircleOfFifthsDelta { get; }
    public bool IsNeighbouringTonalRelative => CircleOfFifthsDelta == CircleOfFifthsDelta.TonalityToggleNeighbor;
    public double TempoFactor { get; }
    public bool PlayedBefore { get; }
    public double Score { get; private set; }

    public abstract DMFloatKey? GetKey(TrackFile track);

    public void AddScore(double otherScore) => Score += otherScore;

    internal static CircleOfFifthsDelta CalculateCircleOfFifthsDelta(DMFloatKey? originKey, DMFloatKey? matchedKey)
    {
        if (originKey is null || matchedKey is null)
            return CircleOfFifthsDelta.Unknown;

        var offset = (matchedKey.RootNote - originKey.RootNote).Value;
        int discreteOffset = ((int)Math.Round(offset)).Modulo(12);

        if (originKey.Tonality == matchedKey.Tonality)
        {
            return discreteOffset switch
            {
                0 => CircleOfFifthsDelta.Equal,
                7 => CircleOfFifthsDelta.Plus7,
                5 => CircleOfFifthsDelta.Minus7,
                _ => CircleOfFifthsDelta.Unknown,
            };
        }

        // The relative minor is 3 semitones below the major root; the relative major 3 above the minor root.
        var relativeOffset = originKey.IsMajor ? 9 : 3;
        return discreteOffset == relativeOffset ? CircleOfFifthsDelta.TonalityToggle : CircleOfFifthsDelta.TonalityToggleNeighbor;
    }

    public static readonly IComparer<SessionTrackMatch> TrackFileComparer =
        Comparer<SessionTrackMatch>.Create((a, b) => a.MatchTrack.CompareTo(b.MatchTrack));
}

public sealed class SessionKeyMatch(CruiseSession session, TrackFile matchTrack, Func<SessionTrackMatch, double> calculateScore)
    : SessionTrackMatch(session, matchTrack, calculateScore)
{
    public override DMFloatKey? GetKey(TrackFile track) => track.Key is null ? null : DMFloatKey.FromDMKey(track.Key);
}

public sealed class SessionN100Match(CruiseSession session, TrackFile matchTrack, Func<SessionTrackMatch, double> calculateScore)
    : SessionTrackMatch(session, matchTrack, calculateScore)
{
    public override DMFloatKey? GetKey(TrackFile track) => track.N100Key;
}

public sealed class SessionTagMatch(CruiseSession session, TrackFile matchTrack, Func<SessionTrackMatch, double> calculateScore)
    : SessionTrackMatch(session, matchTrack, calculateScore)
{
    public override DMFloatKey? GetKey(TrackFile track) => track.Key is null ? null : DMFloatKey.FromDMKey(track.Key);
}
