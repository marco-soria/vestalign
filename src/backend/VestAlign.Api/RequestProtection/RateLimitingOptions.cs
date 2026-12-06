using System.ComponentModel.DataAnnotations;

namespace VestAlign.Api.RequestProtection;

/// <summary>
/// Limits from the <c>RateLimiting</c> section, validated on start. No defaults in code: <c>appsettings.json</c> holds
/// the production values (contract row 13), so a missing section fails the start instead of running without limits.
/// </summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Policy <c>reads</c>: requests per minute (fixed window).</summary>
    [Range(1, int.MaxValue)]
    public int ReadsPerMinute { get; set; }

    /// <summary>The global limiter and policy <c>anonymous</c>: requests per minute per client IP (fixed window).</summary>
    [Range(1, int.MaxValue)]
    public int AnonymousPerMinute { get; set; }

    /// <summary>Policy <c>uploads</c>: token bucket size and refill per minute.</summary>
    [Range(1, int.MaxValue)]
    public int UploadsPerMinute { get; set; }

    /// <summary>Policy <c>assessments</c>: requests per minute (fixed window).</summary>
    [Range(1, int.MaxValue)]
    public int AssessmentsPerMinute { get; set; }
}
