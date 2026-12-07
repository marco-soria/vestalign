using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.Embeddings;

/// <summary>
/// Which prospectus sections are cut into chunks, in order, and the longest chunk in characters (ADR-0009). The seed
/// stores no text: the Api recomputes chunk text from the stored sections with the policy version named in the seed.
/// </summary>
public sealed record ChunkingPolicy(int Version, IReadOnlyList<SectionKind> Sections, int MaxChunkLength);

/// <summary>Every chunking policy ever published. Add a version next to the others; never edit one.</summary>
public static class ChunkingPolicies
{
    /// <summary>Brief #17: objective, strategies and risks; at most 1 000 characters per chunk.</summary>
    public static ChunkingPolicy V1 { get; } = new(
        1,
        [SectionKind.InvestmentObjective, SectionKind.PrincipalInvestmentStrategies, SectionKind.PrincipalRisks],
        1_000);

    public static ChunkingPolicy Current => V1;

    /// <summary>The policy with the given version, or null when none was published.</summary>
    public static ChunkingPolicy? Find(int version) => version == V1.Version ? V1 : null;
}
