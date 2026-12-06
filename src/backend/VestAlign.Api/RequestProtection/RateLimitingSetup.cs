using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace VestAlign.Api.RequestProtection;

/// <summary>
/// Built-in ASP.NET Core rate limiting, on by default (contract row 13; adapted from FinGuard D-313). A global limiter
/// charges every request to its <see cref="RequestPartition"/>: the signed-in user (reads limit) or the client IP
/// (anonymous limit). Named policies add their own limit on top, per user where there is one; <c>anonymous</c> is always
/// per IP. Counters live in this process's memory.
/// </summary>
public static partial class RateLimitingSetup
{
    public const string ExceededCode = "RateLimit.Exceeded";

    // RFC 6585 defines 429; ASP.NET Core's ProblemDetails defaults have no type for it.
    private const string ExceededType = "https://tools.ietf.org/html/rfc6585#section-4";
    private const string GlobalPolicy = "global";

    public static IHostApplicationBuilder AddVestAlignRateLimiting(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<RateLimitingOptions>()
            .BindConfiguration(RateLimitingOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var partition = RequestPartition.For(context);
                var limits = Limits(context);
                return FixedWindow(partition.Key, partition.IsUser ? limits.ReadsPerMinute : limits.AnonymousPerMinute);
            });
            options.AddPolicy(RateLimitPolicies.Reads, context =>
                FixedWindow(RequestPartition.For(context).Key, Limits(context).ReadsPerMinute));
            options.AddPolicy(RateLimitPolicies.Anonymous, context =>
                FixedWindow(ClientIp(context), Limits(context).AnonymousPerMinute));
            options.AddPolicy(RateLimitPolicies.Assessments, context =>
                FixedWindow(RequestPartition.For(context).Key, Limits(context).AssessmentsPerMinute));
            options.AddPolicy(RateLimitPolicies.Uploads, context =>
            {
                var perMinute = Limits(context).UploadsPerMinute;
                return RateLimitPartition.GetTokenBucketLimiter(RequestPartition.For(context).Key, _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = perMinute,
                    TokensPerPeriod = perMinute,
                    ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                });
            });
            options.OnRejected = OnRejectedAsync;
        });
        return builder;
    }

    /// <summary>The <c>Retry-After</c> value: whole seconds, rounded up, at least 1.</summary>
    public static int RetryAfterSeconds(TimeSpan delay) => Math.Max(1, (int)Math.Ceiling(delay.TotalSeconds));

    private static RateLimitPartition<string> FixedWindow(string key, int perMinute) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = perMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        });

    // The partition key: never logged. No address (in-process test server): every such caller shares one partition.
    private static string ClientIp(HttpContext context) =>
        $"{RequestPartition.IpKind}:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

    private static RateLimitingOptions Limits(HttpContext context) =>
        context.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value;

    private static async ValueTask OnRejectedAsync(OnRejectedContext rejected, CancellationToken cancellationToken)
    {
        var context = rejected.HttpContext;
        if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var delay))
        {
            context.Response.Headers.RetryAfter = RetryAfterSeconds(delay).ToString(CultureInfo.InvariantCulture);
        }

        // The policy name only: never the client IP, the user or the path.
        var policy = context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName ?? GlobalPolicy;
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(RateLimitingSetup));
        LogRejected(logger, policy);

        await context.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Type = ExceededType,
                Title = "Too many requests",
                Detail = "The request limit was reached. Try again later.",
                Extensions = { ["code"] = ExceededCode },
            },
        });
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Request rejected by rate limit policy {Policy}")]
    private static partial void LogRejected(ILogger logger, string policy);
}
