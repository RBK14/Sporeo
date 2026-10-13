using Sporeo.BuildingBlocks.Domain.Results;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Infrastructure.Integration.Providers;

/// <inheritdoc />
internal sealed class ExternalProviderClientRegistry(IEnumerable<IExternalProviderClient> clients)
    : IExternalProviderClientRegistry
{
    /// <inheritdoc />
    public Result<IExternalProviderClient> Resolve(string providerName)
    {
        var client = clients.FirstOrDefault(c =>
            string.Equals(c.ProviderName, providerName, StringComparison.OrdinalIgnoreCase));

        return client is null
            ? Result.Failure<IExternalProviderClient>(Errors.ExternalProvider.ProviderNotRegistered(providerName))
            : Result.Success(client);
    }
}
