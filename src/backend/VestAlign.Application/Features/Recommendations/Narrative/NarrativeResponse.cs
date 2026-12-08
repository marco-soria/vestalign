namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// The plain-text summary of a recommendation, rendered on read from its stored facts with the template version it
/// names. <c>Context</c> is the optional context paragraph of Brief #20; null until then.
/// </summary>
public sealed record NarrativeResponse(int TemplateVersion, IReadOnlyList<string> Paragraphs, string? Context);
