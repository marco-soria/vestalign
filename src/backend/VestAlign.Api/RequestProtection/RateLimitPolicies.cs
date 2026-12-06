namespace VestAlign.Api.RequestProtection;

/// <summary>Named policies for <c>RequireRateLimiting</c>; endpoints of later slices pick one.</summary>
public static class RateLimitPolicies
{
    public const string Reads = "reads";
    public const string Anonymous = "anonymous";
    public const string Uploads = "uploads";
    public const string Assessments = "assessments";
}
