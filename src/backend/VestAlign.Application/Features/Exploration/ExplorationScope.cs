using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Exploration;

public static class ExplorationErrors
{
    public static readonly Error InstrumentNotRecommended = Error.NotFound(
        "Exploration.InstrumentNotRecommended", "The instrument is not the primary pick or in the shortlist of this recommendation.");

    public static readonly Error RiskTopicNotFound = Error.NotFound("RiskTopic.NotFound", "The risk topic does not exist.");
}

/// <summary>
/// The candidates of a recommendation-scoped exploration (Brief #18): funds eligible in the stored snapshot and active
/// now, with their usable chunks. Pure; the queries rank, this class only filters, maps roles and builds evidence.
/// </summary>
public sealed class ExplorationScope
{
    private readonly RecommendationResponse _recommendation;
    private readonly Dictionary<string, string> _activeNames;
    private readonly ILookup<string, UsableChunk> _chunksByTicker;
    private readonly Dictionary<string, UsableChunk> _chunksById;

    public ExplorationScope(RecommendationResponse recommendation, IEnumerable<InstrumentDetail> active, UsableChunkSet chunks)
    {
        ArgumentNullException.ThrowIfNull(recommendation);
        ArgumentNullException.ThrowIfNull(active);
        ArgumentNullException.ThrowIfNull(chunks);
        _recommendation = recommendation;
        _activeNames = active.ToDictionary(i => i.Ticker, i => i.Name, StringComparer.Ordinal);
        _chunksByTicker = chunks.Chunks.ToLookup(c => c.Ticker, StringComparer.Ordinal);
        _chunksById = chunks.Chunks.ToDictionary(c => c.Id, StringComparer.Ordinal);
    }

    public ExplorationRole RoleOf(string ticker) =>
        _recommendation.Primary?.Instrument.Ticker == ticker ? ExplorationRole.Primary
        : _recommendation.Shortlist.Any(r => r.Instrument.Ticker == ticker) ? ExplorationRole.Shortlist
        : ExplorationRole.None;

    /// <summary>The snapshot's name of a primary or shortlisted fund, the current one while it is active.</summary>
    public string RecommendedName(string ticker) =>
        _activeNames.GetValueOrDefault(ticker)
        ?? _recommendation.Shortlist.Prepend(_recommendation.Primary).First(r => r?.Instrument.Ticker == ticker)!.Instrument.Name;

    /// <summary>Eligible in the snapshot and active now, in snapshot order, the excluded ticker left out.</summary>
    public IReadOnlyList<string> Candidates(string? excluded = null) =>
        [.. _recommendation.Outcomes
            .Where(o => o.Eligible && o.Ticker != excluded && _activeNames.ContainsKey(o.Ticker))
            .Select(o => o.Ticker)];

    public IReadOnlyList<string> ChunkIdsOf(IEnumerable<string> tickers) =>
        [.. tickers.SelectMany(t => _chunksByTicker[t]).Select(c => c.Id)];

    public int CountWithoutChunks(IEnumerable<string> tickers) => tickers.Count(t => !_chunksByTicker.Contains(t));

    /// <summary>Ranks 1..n in query order, each with the excerpt of its best chunk cut like a citation.</summary>
    public IReadOnlyList<ExplorationItem> Items(IReadOnlyList<SemanticMatch> matches)
    {
        ArgumentNullException.ThrowIfNull(matches);
        var policy = CitationPolicies.Current;
        return [.. matches.Select((m, i) =>
        {
            var chunk = _chunksById[m.ChunkId];
            var excerpt = ExcerptBuilder.Build(chunk.Text, policy.ExcerptLimit, policy.MinimumSentenceKeep);
            return new ExplorationItem(m.Ticker, _activeNames[m.Ticker], i + 1, RoleOf(m.Ticker), new ExplorationMatch(chunk.Section, excerpt.Text));
        })];
    }
}
