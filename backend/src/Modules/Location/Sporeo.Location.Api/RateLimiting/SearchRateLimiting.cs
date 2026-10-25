using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.RateLimiting;
using Sporeo.Location.Api.Configuration;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Api.RateLimiting;

/// <summary>
/// Per-client rate limiting of the location search endpoints. Each request is billed by Google,
/// so one client must not be able to run up the bill or use up the shared provider limit of everyone else.
/// </summary>
internal static class SearchRateLimiting
{
    public const string AutocompletePolicy = "search-autocomplete";
    public const string DetailsPolicy = "search-details";

    public static IServiceCollection AddSearchRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<SearchRateLimitOptions>()
            .Bind(configuration.GetSection(SearchRateLimitOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => IsValid(options.Autocomplete) && IsValid(options.Details),
                "Search:RateLimiting limits require a PermitLimit of 1-10000, a positive Window and 1-100 SegmentsPerWindow.")
            .ValidateOnStart();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(AutocompletePolicy, context => CreatePartition(context, options => options.Autocomplete));
            limiter.AddPolicy(DetailsPolicy, context => CreatePartition(context, options => options.Details));
            limiter.OnRejected = WriteRejectionAsync;
        });

        return services;
    }

    // Behind the gateway RemoteIpAddress is the client address that UseForwardedHeaders takes from the trusted proxies
    // (ForwardedHeaders section); a request that comes straight from a client keeps its own address. An IPv6 client
    // counts by its /64 network.
    private static RateLimitPartition<string> CreatePartition(
        HttpContext context,
        Func<SearchRateLimitOptions, SlidingWindowLimit> selectLimit)
    {
        var limit = selectLimit(context.RequestServices.GetRequiredService<IOptions<SearchRateLimitOptions>>().Value);
        var clientKey = ClientAddressKey.From(context.Connection.RemoteIpAddress);

        return SlidingWindowRateLimiting.CreatePartition(clientKey, limit);
    }

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;

        SlidingWindowRateLimiting.SetRetryAfter(context, GetSegmentLength(httpContext));

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = Errors.Search.TooManyRequests.Message,
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["code"] = Errors.Search.TooManyRequests.Code;

        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
    }

    // The sliding window limiter reports no retry-after; the oldest segment, and its permits, expire one segment later.
    private static TimeSpan? GetSegmentLength(HttpContext httpContext)
    {
        var policyName = httpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
        var options = httpContext.RequestServices.GetRequiredService<IOptions<SearchRateLimitOptions>>().Value;

        SlidingWindowLimit? limit = policyName switch
        {
            AutocompletePolicy => options.Autocomplete,
            DetailsPolicy => options.Details,
            _ => null
        };

        return limit?.SegmentLength;
    }

    private static bool IsValid(SlidingWindowLimit? limit) => limit?.IsValid() == true;
}
