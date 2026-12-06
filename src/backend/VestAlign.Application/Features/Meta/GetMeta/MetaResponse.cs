namespace VestAlign.Application.Features.Meta.GetMeta;

/// <param name="SuitabilityPolicyVersion">The current suitability policy version, the one new assessments use.</param>
public sealed record MetaResponse(string ApiVersion, string BuildVersion, string Disclaimer, int SuitabilityPolicyVersion);
