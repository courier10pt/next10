using Next.Modulo;
using Next.Tonality;

namespace Next.Session;

public abstract class BaseScoreCalculation
{
    public const double BaseScore = 3.0;
    public const double TempoOffsetPenaltyFactor = -0.8;
    public const double DeltaPlayedBefore = -2.0;
    public const double NewTrackBonus = 0.50;

    public abstract double Execute(SessionTrackMatch match);

    /// <summary>
    /// Tracks run in sync when the tempo factor is a power of 2; the remaining deviation must be compensated
    /// by pitching. Pitching about one semitone (~6%) is fine, beyond two semitones a track loses its intent.
    /// </summary>
    protected static double GetTempoOffsetScore(SessionTrackMatch match)
    {
        var tempoOffsetSTMod12 = Math.Log(match.TempoFactor, DMPitchedKey.SemitoneFactor).Modulo(12);
        var stDistancePhase = tempoOffsetSTMod12 > 6 ? 12 - tempoOffsetSTMod12 : tempoOffsetSTMod12;
        return TempoOffsetPenaltyFactor * Math.Pow(stDistancePhase, 1.1);
    }

    protected static double GetLoveScore(SessionTrackMatch match) =>
        match.Session.FavorLikes && match.MatchTrack.Ranking.Value is int ranking
            ? 0.5 * (ranking - 3)
            : 0;

    /// <summary>Bonus decreasing quadratically over roughly two years since import.</summary>
    protected static double GetNewTrackScore(SessionTrackMatch match)
    {
        if (!match.Session.FavorNewTracks || match.MatchTrack.ImportDate is not DateTime importDate)
            return 0;

        const double maxAgeDays = 30.0 * 24.0;
        double ageDays = Math.Min(DateTime.Now.Subtract(importDate).Days, maxAgeDays);
        double penalty = Math.Pow(ageDays, 2.0) / Math.Pow(maxAgeDays, 2.0);
        return (1.0 - penalty) * NewTrackBonus;
    }
}

public sealed class KeyMatchScoreCalculation : BaseScoreCalculation
{
    public override double Execute(SessionTrackMatch match) =>
        BaseScore + GetLoveScore(match) + GetNewTrackScore(match);
}

public sealed class N100ScoreCalculation : BaseScoreCalculation
{
    public const double CentimeOffsetScoreFactor = 10.0;
    public const double NeighbouringTonalRelativePenalty = 0.30;

    public override double Execute(SessionTrackMatch match) =>
        BaseScore
        + GetTempoOffsetScore(match)
        + GetCentimeOffsetScore(match)
        + GetLoveScore(match)
        + GetNewTrackScore(match)
        + (match.IsNeighbouringTonalRelative ? -NeighbouringTonalRelativePenalty : 0);

    private static double GetCentimeOffsetScore(SessionTrackMatch match) =>
        -CentimeOffsetScoreFactor * Math.Abs((match.SemitoneOffset?.Value ?? 0) / Centime.Cent);
}
