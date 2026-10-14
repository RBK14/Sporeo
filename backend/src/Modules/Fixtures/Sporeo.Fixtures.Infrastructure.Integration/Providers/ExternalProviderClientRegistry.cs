using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Infrastructure.Integration.Providers;

/// <inheritdoc />
internal sealed class ExternalProviderClientRegistry(IEnumerable<IExternalProviderClient> clients)
    : IExternalProviderClientRegistry
{
    /// <inheritdoc />
    public Result<IExternalProviderClient> Resolve(ExternalProviderKey providerKey)
    {
        var client = clients.FirstOrDefault(c => c.ProviderKey == providerKey);

        return client is null
            ? Result.Failure<IExternalProviderClient>(Errors.ExternalProvider.ProviderNotRegistered(providerKey.Value))
            : Result.Success(client);
    }
}
