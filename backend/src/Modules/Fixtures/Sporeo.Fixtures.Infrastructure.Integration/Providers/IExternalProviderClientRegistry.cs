using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Fixtures.Infrastructure.Integration.Providers;

/// <summary>
/// Selects the <see cref="IExternalProviderClient"/> that serves a given provider.
/// </summary>
internal interface IExternalProviderClientRegistry
{
    /// <summary>
    /// Gets the client registered for the given provider name.
    /// </summary>
    /// <param name="providerName">The external provider name stored on the league.</param>
    /// <returns>The matching client, or a failure when no client is registered for the provider.</returns>
    Result<IExternalProviderClient> Resolve(string providerName);
}
