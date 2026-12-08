namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// The plain-text summary of a recommendation, rendered on read from its stored facts with the template version it
/// names. <c>Context</c> is the optional, precomputed context paragraph (ADR-0010); null when the catalog has no entry
/// for the recommendation's key.
/// </summary>
public sealed record NarrativeResponse(int TemplateVersion, IReadOnlyList<string> Paragraphs, NarrativeContext? Context);
