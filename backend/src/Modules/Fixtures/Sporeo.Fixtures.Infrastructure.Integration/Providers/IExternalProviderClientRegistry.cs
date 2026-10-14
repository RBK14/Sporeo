using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Integration.Providers;

/// <summary>
/// Selects the <see cref="IExternalProviderClient"/> that serves a given provider.
/// </summary>
internal interface IExternalProviderClientRegistry
{
    /// <summary>
    /// Gets the client registered for the given provider key.
    /// </summary>
    /// <param name="providerKey">The provider key stored on the league.</param>
    /// <returns>The matching client, or a failure when no client is registered for the provider.</returns>
    Result<IExternalProviderClient> Resolve(ExternalProviderKey providerKey);
}
