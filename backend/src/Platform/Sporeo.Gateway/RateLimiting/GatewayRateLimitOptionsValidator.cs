using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.RateLimiting;

namespace Sporeo.Gateway.RateLimiting;

/// <summary>
/// Rejects a limit out of range and names it, so a wrong value stops the host instead of letting every request
/// through or none.
/// </summary>
internal sealed class GatewayRateLimitOptionsValidator : IValidateOptions<GatewayRateLimitOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, GatewayRateLimitOptions options)
    {
        var failures = new List<string>();

        Check(options.Anonymous, nameof(GatewayRateLimitOptions.Anonymous), failures);
        Check(options.Authenticated, nameof(GatewayRateLimitOptions.Authenticated), failures);

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static void Check(SlidingWindowLimit? limit, string limitName, List<string> failures)
    {
        if (limit?.IsValid() != true)
        {
            failures.Add(
                $"{GatewayRateLimitOptions.SectionName}:{limitName} requires a PermitLimit of 1-10000, " +
                "a positive Window and 1-100 SegmentsPerWindow.");
        }
    }
}
