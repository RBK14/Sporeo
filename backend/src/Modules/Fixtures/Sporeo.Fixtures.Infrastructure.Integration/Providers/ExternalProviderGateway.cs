using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Infrastructure.Integration.Providers;

/// <inheritdoc />
internal sealed class ExternalProviderGateway(
    ILeagueReadStore leagueReadStore,
    IExternalProviderClientRegistry clientRegistry,
    ILogger<ExternalProviderGateway> logger) : IExternalProviderGateway
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchShortTermFixturesAsync(
        LeagueId leagueId,
        CancellationToken cancellationToken = default)
    {
        var target = await ResolveAsync(leagueId, cancellationToken);
        if (target.IsFailure)
            return Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(target.Error);

        var (client, providerLeagueId) = target.Value;
        return await client.FetchShortTermFixturesAsync(providerLeagueId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchLongTermFixturesAsync(
        LeagueId leagueId,
        string seasonName,
        CancellationToken cancellationToken = default)
    {
        var target = await ResolveAsync(leagueId, cancellationToken);
        if (target.IsFailure)
            return Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(target.Error);

        var (client, providerLeagueId) = target.Value;
        return await client.FetchLongTermFixturesAsync(providerLeagueId, seasonName, cancellationToken);
    }

    // Translates the internal league id to the provider's league id and picks the client that serves the provider.
    private async Task<Result<(IExternalProviderClient Client, string ProviderLeagueId)>> ResolveAsync(
        LeagueId leagueId,
        CancellationToken cancellationToken)
    {
        var league = await leagueReadStore.GetLeagueExternalProviderDataAsync(leagueId, cancellationToken);
        if (league is null)
            return Result.Failure<(IExternalProviderClient, string)>(DomainErrors.League.NotFound(leagueId));

        if (string.IsNullOrWhiteSpace(league.ProviderKey) || string.IsNullOrWhiteSpace(league.ProviderId))
            return Result.Failure<(IExternalProviderClient, string)>(DomainErrors.League.NotLinkedToProvider);

        var clientResult = clientRegistry.Resolve(ExternalProviderKey.FromValue(league.ProviderKey));
        if (clientResult.IsFailure)
            return Result.Failure<(IExternalProviderClient, string)>(clientResult.Error);

        logger.LogDebug(
            "League {LeagueId} translated to {Provider} league {ProviderLeagueId}.",
            leagueId.Value,
            league.ProviderKey,
            league.ProviderId);

        return Result.Success((clientResult.Value, league.ProviderId));
    }
}
