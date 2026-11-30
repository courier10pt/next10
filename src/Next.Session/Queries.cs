using Next.Tonality;
using Next.Tracks;

namespace Next.Session;

/// <summary>Tag filter: all of <see cref="Ands"/> and at least one of <see cref="Ors"/> (when given).</summary>
/// <remarks>A criterion matches a tag by value or by <c>Category:Value</c>, case-insensitively.</remarks>
public sealed record TagsCriteria(IReadOnlyList<string> Ands, IReadOnlyList<string> Ors)
{
    public bool IsEmpty => Ands.Count == 0 && Ors.Count == 0;
}

public sealed class MatchCriteria
{
    public MatchCriteria(CruiseSession session, TagsCriteria? tagsCriteria = null)
    {
        Session = session;
        TagsCriteria = tagsCriteria;
    }

    public CruiseSession Session { get; }
    public TagsCriteria? TagsCriteria { get; }
    public TrackFile? MasterTrack => Session.MasterTrack;
}

public sealed class KeyMatchQuery(KeyMatchScoreCalculation scoreCalculation)
{
    public IEnumerable<SessionTrackMatch> Execute(SessionDataContext context, CruiseSession session)
    {
        if (session.MasterTrack?.Key is not { } masterKey)
            yield break;

        foreach (var key in masterKey.GetCompatibleKeys(session.TTNeighbors).Distinct())
        {
            foreach (var track in context.GetTracksWithKey(key))
                yield return new SessionKeyMatch(session, track, scoreCalculation.Execute);
        }
    }
}

public sealed class N100KeyMatchQuery(N100ScoreCalculation scoreCalculation, CentimeOffset maxOffset)
{
    public const double BPMRange = 0.10;

    public IEnumerable<SessionTrackMatch> Execute(SessionDataContext context, CruiseSession session)
    {
        if (session.MasterTrack?.N100Key is not { } masterKey)
            yield break;

        var seen = new HashSet<TrackFile>();
        foreach (var key in masterKey.GetCompatibleKeys(session.TTNeighbors))
        {
            var slice = context.GetN100Slice(key, maxOffset);
            if (session.LimitBPMRange)
            {
                var maxBPM = session.BPM * (1.0 + BPMRange);
                var minBPM = session.BPM * (1.0 - BPMRange);
                slice = slice.Where(m => m.BPM <= maxBPM && m.BPM >= minBPM);
            }

            foreach (var track in slice)
            {
                if (seen.Add(track))
                    yield return new SessionN100Match(session, track, scoreCalculation.Execute);
            }
        }
    }
}

public sealed class TagsQuery
{
    public IEnumerable<SessionTrackMatch> Execute(SessionDataContext context, CruiseSession session, TagsCriteria criteria)
    {
        if (criteria.IsEmpty || session.MasterTrack is null)
            yield break;

        foreach (var track in context.AllTracks())
        {
            if (!criteria.Ands.All(c => HasTag(track, c)))
                continue;

            var orMatches = criteria.Ors.Count(c => HasTag(track, c));
            if (criteria.Ors.Count > 0 && orMatches == 0)
                continue;

            yield return new SessionTagMatch(session, track, _ => orMatches);
        }
    }

    private static bool HasTag(TrackFile track, string criterion) => track.Tags.Any(tag =>
        tag.Value.Equals(criterion, StringComparison.OrdinalIgnoreCase)
        || $"{tag.CategoryName}:{tag.Value}".Equals(criterion, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Finds tracks to play next: compatible keys and/or tags, excluding tracks already played.</summary>
public sealed class MatchQuery(N100KeyMatchQuery n100Query, KeyMatchQuery keyMatchQuery, TagsQuery tagsQuery)
{
    public static MatchQuery CreateDefault() => new(
        new N100KeyMatchQuery(new N100ScoreCalculation(), new CentimeOffset(20)),
        new KeyMatchQuery(new KeyMatchScoreCalculation()),
        new TagsQuery());

    public IReadOnlyList<SessionTrackMatch> Execute(SessionDataContext context, MatchCriteria criteria)
    {
        var session = criteria.Session;
        if (session.MasterTrack is null)
            return [];

        bool Eligible(SessionTrackMatch match) =>
            !session.PlaylistContains(match.MatchTrack) && match.MatchTrack.IsWorldMusic == session.WorldMusic;

        var keyMatches = (session.N100 ? n100Query.Execute(context, session) : keyMatchQuery.Execute(context, session))
            .Where(Eligible)
            .ToList();

        if (criteria.TagsCriteria is not { IsEmpty: false } tagsCriteria)
            return keyMatches.OrderByDescending(m => m.Score).ToList();

        var tagMatches = tagsQuery.Execute(context, session, tagsCriteria)
            .Where(Eligible)
            .ToDictionary(m => m.MatchTrack);

        var result = new List<SessionTrackMatch>();
        foreach (var keyMatch in keyMatches)
        {
            if (tagMatches.TryGetValue(keyMatch.MatchTrack, out var tagMatch))
            {
                keyMatch.AddScore(tagMatch.Score);
                result.Add(keyMatch);
            }
        }
        return result.OrderByDescending(m => m.Score).ToList();
    }
}
