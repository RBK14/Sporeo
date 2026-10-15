using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Sporeo.Location.Infrastructure.Configuration;

namespace Sporeo.Location.Infrastructure.Health;

/// <summary>
/// Health check that verifies Nominatim base URL is reachable.
/// </summary>
public sealed class NominatimHealthCheck(
    IHttpClientFactory httpClientFactory,
    IOptions<NominatimOptions> options) : IHealthCheck
{
    /// <summary>
    /// Named HTTP client used by this health check.
    /// </summary>
    public const string HttpClientName = nameof(NominatimHealthCheck);

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            var statusUrl = options.Value.BaseUrl.TrimEnd('/') + "/status.php";
            using var response = await client.GetAsync(statusUrl, cancellationToken);

            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy("Nominatim is reachable.")
                : HealthCheckResult.Degraded($"Nominatim returned {(int)response.StatusCode}.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded("Nominatim is unreachable.", ex);
        }
    }
}
