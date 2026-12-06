namespace VestAlign.Application.Features.Meta.GetMeta;

/// <param name="SuitabilityPolicyVersion">The active suitability policy; null until Phase 1 stores one.</param>
public sealed record MetaResponse(string ApiVersion, string BuildVersion, string Disclaimer, string? SuitabilityPolicyVersion);
