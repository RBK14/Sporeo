using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Catalogs.Abstractions;
using Sporeo.Fixtures.Application.Catalogs.Common;
using Sporeo.Fixtures.Application.Catalogs.Refresh;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Catalogs.Refresh;

public sealed class CatalogRefresherTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(5);

    private readonly IExternalProviderCatalogClient _catalogClient = Substitute.For<IExternalProviderCatalogClient>();
    private readonly ICacheService _cacheService = Substitute.For<ICacheService>();

    private readonly IReadOnlyList<ExternalProviderSportDto> _sports =
        [new ExternalProviderSportDto("sport-1", TestProviders.Key(), "Football")];

    private readonly IReadOnlyList<ExternalProviderLeagueDto> _leagues =
        [new ExternalProviderLeagueDto("league-1", TestProviders.Key(), "Football", "Premier League", "England")];

    public CatalogRefresherTests()
    {
        _catalogClient.ProviderKey.Returns(TestProviders.Key());
        _catalogClient.FetchSportsAsync(Arg.Any<CancellationToken>()).Returns(Result.Success(_sports));
        _catalogClient.FetchLeaguesAsync(Arg.Any<CancellationToken>()).Returns(Result.Success(_leagues));
    }

    [Fact]
    public async Task RefreshAsync_Scheduled_ShouldCacheBothListsWithoutExpirationAndTheRefreshTime()
    {
        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Scheduled, CancellationToken.None);

        result.Value.Should().Be(CatalogRefreshOutcome.Refreshed);
        await _cacheService.Received(1).SetAsync(
            CatalogCacheKeys.SportsKey(TestProviders.Key()), _sports, null, Arg.Any<CancellationToken>());
        await _cacheService.Received(1).SetAsync(
            CatalogCacheKeys.LeaguesKey(TestProviders.Key()), _leagues, null, Arg.Any<CancellationToken>());
        await _cacheService.Received(1).SetAsync(
            CatalogCacheKeys.RefreshedAtKey(TestProviders.Key()), Now, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshAsync_WhenTheProviderFails_ShouldKeepTheCachedCatalog()
    {
        _catalogClient.FetchLeaguesAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IReadOnlyList<ExternalProviderLeagueDto>>(AppErrors.ExternalProvider.RateLimited));

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Scheduled, CancellationToken.None);

        result.Error.Should().Be(AppErrors.ExternalProvider.RateLimited);
        _cacheService.ReceivedCalls().Should().NotContain(call => call.GetMethodInfo().Name == nameof(ICacheService.SetAsync));
    }

    [Fact]
    public async Task RefreshAsync_WhenTheProviderReturnsAnEmptyList_ShouldKeepTheCachedCatalog()
    {
        _catalogClient.FetchSportsAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyList<ExternalProviderSportDto>>([]));

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Scheduled, CancellationToken.None);

        result.Error.Should().Be(AppErrors.ExternalProvider.InvalidPayload);
        _cacheService.ReceivedCalls().Should().NotContain(call => call.GetMethodInfo().Name == nameof(ICacheService.SetAsync));
    }

    [Fact]
    public async Task RefreshAsync_IfEmptyWithACachedCatalog_ShouldSkipTheProvider()
    {
        CacheReturnsCatalog();

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.IfEmpty, CancellationToken.None);

        result.Value.Should().Be(CatalogRefreshOutcome.Skipped);
        await _catalogClient.DidNotReceive().FetchSportsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshAsync_IfEmptyWithoutACachedCatalog_ShouldRefresh()
    {
        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.IfEmpty, CancellationToken.None);

        result.Value.Should().Be(CatalogRefreshOutcome.Refreshed);
    }

    [Fact]
    public async Task RefreshAsync_ManualWithinTheCooldown_ShouldSkipTheProvider()
    {
        RefreshedAt(Now - Cooldown + TimeSpan.FromSeconds(1));

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Manual, CancellationToken.None);

        result.Value.Should().Be(CatalogRefreshOutcome.Skipped);
        await _catalogClient.DidNotReceive().FetchSportsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshAsync_ManualAfterTheCooldown_ShouldRefresh()
    {
        RefreshedAt(Now - Cooldown);

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Manual, CancellationToken.None);

        result.Value.Should().Be(CatalogRefreshOutcome.Refreshed);
    }

    [Fact]
    public async Task RefreshAsync_ScheduledWithinTheCooldown_ShouldRefresh()
    {
        RefreshedAt(Now);

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Scheduled, CancellationToken.None);

        result.Value.Should().Be(CatalogRefreshOutcome.Refreshed);
    }

    private void CacheReturnsCatalog()
    {
        _cacheService.GetAsync<List<ExternalProviderSportDto>>(CatalogCacheKeys.SportsKey(TestProviders.Key()), Arg.Any<CancellationToken>())
            .Returns([.. _sports]);
        _cacheService.GetAsync<List<ExternalProviderLeagueDto>>(CatalogCacheKeys.LeaguesKey(TestProviders.Key()), Arg.Any<CancellationToken>())
            .Returns([.. _leagues]);
    }

    private void RefreshedAt(DateTimeOffset refreshedAt) =>
        _cacheService.GetAsync<DateTimeOffset?>(CatalogCacheKeys.RefreshedAtKey(TestProviders.Key()), Arg.Any<CancellationToken>())
            .Returns(refreshedAt);

    private CatalogRefresher CreateRefresher() =>
        new(_catalogClient, _cacheService, new CatalogRefreshSettings(Cooldown), new FixedTimeProvider(Now));

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
