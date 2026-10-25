using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Sporeo.Gateway.Observability;

namespace Sporeo.Gateway.Cors;

/// <summary>
/// The CORS policy of the backend. Browsers reach only the gateway, so the services have none.
/// </summary>
internal static class GatewayCorsExtensions
{
    /// <summary>
    /// The name of the policy the whole gateway applies.
    /// </summary>
    public const string PolicyName = "Gateway";

    private static readonly TimeSpan PreflightMaxAge = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Registers the policy that allows the validated <see cref="GatewayCorsOptions.AllowedOrigins"/>.
    /// </summary>
    public static IServiceCollection AddGatewayCors(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GatewayCorsOptions>()
            .Bind(configuration.GetSection(GatewayCorsOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<GatewayCorsOptions>, GatewayCorsOptionsValidator>());

        services.AddCors();
        services.AddSingleton<IConfigureOptions<CorsOptions>, ConfigureGatewayCorsPolicy>();

        return services;
    }

    private sealed class ConfigureGatewayCorsPolicy(IOptions<GatewayCorsOptions> gatewayCors)
        : IConfigureOptions<CorsOptions>
    {
        public void Configure(CorsOptions options) =>
            options.AddPolicy(PolicyName, policy => policy
                .WithOrigins(gatewayCors.Value.AllowedOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader()
                // The clients send bearer tokens, not cookies, so no credentials. The 429 of the rate limits carries
                // Retry-After, a created resource its Location and every response its correlation id; scripts read only
                // the headers listed here.
                .WithExposedHeaders("Retry-After", "Location", CorrelationIdExtensions.HeaderName)
                .SetPreflightMaxAge(PreflightMaxAge));
    }
}
