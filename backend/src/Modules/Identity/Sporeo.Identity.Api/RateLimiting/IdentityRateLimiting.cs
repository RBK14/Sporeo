using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Sporeo.Identity.Api.Configuration;
using Errors = Sporeo.Identity.Core.Common.Errors;

namespace Sporeo.Identity.Api.RateLimiting;

/// <summary>
/// Per-client rate limiting of the endpoints that accept requests without a token.
/// </summary>
internal static class IdentityRateLimiting
{
    public const string TokenPolicy = "identity-token";

    public static IServiceCollection AddIdentityRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<IdentityRateLimitOptions>()
            .Bind(configuration.GetSection(IdentityRateLimitOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => IsValid(options.Token),
                "Identity:RateLimiting limits require a PermitLimit of 1-10000, a positive Window and 1-100 SegmentsPerWindow.")
            .ValidateOnStart();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(TokenPolicy, context => CreatePartition(context, options => options.Token));
            limiter.OnRejected = WriteRejectionAsync;
        });

        return services;
    }

    // TODO: behind a reverse proxy RemoteIpAddress is the proxy's address, so every client would share one partition.
    // Add UseForwardedHeaders with the known proxies before deploying behind one.
    private static RateLimitPartition<string> CreatePartition(
        HttpContext context,
        Func<IdentityRateLimitOptions, SlidingWindowLimit> selectLimit)
    {
        var limit = selectLimit(context.RequestServices.GetRequiredService<IOptions<IdentityRateLimitOptions>>().Value);
        var clientKey = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetSlidingWindowLimiter(clientKey, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = limit.PermitLimit,
            Window = limit.Window,
            SegmentsPerWindow = limit.SegmentsPerWindow,
            QueueLimit = 0
        });
    }

    // A rate limit is not an OAuth error, so the token endpoint answers it with ProblemDetails like every other endpoint.
    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ||
            TryGetSegmentLength(httpContext, out retryAfter))
        {
            httpContext.Response.Headers.RetryAfter =
                Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = Errors.RateLimiting.TooManyRequests.Message,
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["code"] = Errors.RateLimiting.TooManyRequests.Code;

        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
    }

    // The sliding window limiter reports no retry-after; the oldest segment, and its permits, expire one segment later.
    private static bool TryGetSegmentLength(HttpContext httpContext, out TimeSpan segmentLength)
    {
        var policyName = httpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
        var options = httpContext.RequestServices.GetRequiredService<IOptions<IdentityRateLimitOptions>>().Value;

        SlidingWindowLimit? limit = policyName switch
        {
            TokenPolicy => options.Token,
            _ => null
        };

        segmentLength = limit is null ? TimeSpan.Zero : limit.Window / limit.SegmentsPerWindow;
        return limit is not null;
    }

    private static bool IsValid(SlidingWindowLimit? limit) =>
        limit is { PermitLimit: >= 1 and <= 10_000, SegmentsPerWindow: >= 1 and <= 100 } &&
        limit.Window > TimeSpan.Zero;
}
