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
    public async Task RefreshAsync_Scheduled_ShouldCacheBothListsWithoutExpirationAndTheAttemptTime()
    {
        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Scheduled, CancellationToken.None);

        result.Value.Should().Be(CatalogRefreshOutcome.Refreshed);
        await _cacheService.Received(1).SetAsync(
            CatalogCacheKeys.SportsKey(TestProviders.Key()), _sports, null, Arg.Any<CancellationToken>());
        await _cacheService.Received(1).SetAsync(
            CatalogCacheKeys.LeaguesKey(TestProviders.Key()), _leagues, null, Arg.Any<CancellationToken>());
        await _cacheService.Received(1).SetAsync(
            CatalogCacheKeys.AttemptedAtKey(TestProviders.Key()), Now, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshAsync_WhenTheProviderFails_ShouldKeepTheCachedCatalogAndRecordTheAttempt()
    {
        _catalogClient.FetchLeaguesAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IReadOnlyList<ExternalProviderLeagueDto>>(AppErrors.ExternalProvider.RateLimited));

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Scheduled, CancellationToken.None);

        result.Error.Should().Be(AppErrors.ExternalProvider.RateLimited);
        AssertCatalogNotWritten();
        // A failed attempt starts the cooldown too, so repeated manual requests leave the rate-limited provider alone.
        await _cacheService.Received(1).SetAsync(
            CatalogCacheKeys.AttemptedAtKey(TestProviders.Key()), Now, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshAsync_WhenTheProviderReturnsAnEmptyList_ShouldKeepTheCachedCatalog()
    {
        _catalogClient.FetchSportsAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyList<ExternalProviderSportDto>>([]));

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Scheduled, CancellationToken.None);

        result.Error.Should().Be(AppErrors.ExternalProvider.InvalidPayload);
        AssertCatalogNotWritten();
    }

    [Fact]
    public async Task RefreshAsync_IfEmptyWithACachedCatalog_ShouldSkipTheProvider()
    {
        CacheReturnsCatalog();

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.IfEmpty, CancellationToken.None);

        result.Value.Should().Be(CatalogRefreshOutcome.Skipped);
        await _catalogClient.DidNotReceive().FetchSportsAsync(Arg.Any<CancellationToken>());
        AssertNothingWritten();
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
        AttemptedAt(Now - Cooldown + TimeSpan.FromSeconds(1));

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Manual, CancellationToken.None);

        result.Value.Should().Be(CatalogRefreshOutcome.Skipped);
        await _catalogClient.DidNotReceive().FetchSportsAsync(Arg.Any<CancellationToken>());
        // A skipped request does not extend the cooldown.
        AssertNothingWritten();
    }

    [Fact]
    public async Task RefreshAsync_ManualAfterTheCooldown_ShouldRefresh()
    {
        AttemptedAt(Now - Cooldown);

        var result = await CreateRefresher().RefreshAsync(CatalogRefreshMode.Manual, CancellationToken.None);

        result.Value.Should().Be(CatalogRefreshOutcome.Refreshed);
    }

    [Fact]
    public async Task RefreshAsync_ScheduledWithinTheCooldown_ShouldRefresh()
    {
        AttemptedAt(Now);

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

    private void AttemptedAt(DateTimeOffset attemptedAt) =>
        _cacheService.GetAsync<DateTimeOffset?>(CatalogCacheKeys.AttemptedAtKey(TestProviders.Key()), Arg.Any<CancellationToken>())
            .Returns(attemptedAt);

    private void AssertCatalogNotWritten()
    {
        var catalogKeys = new[] { CatalogCacheKeys.SportsKey(TestProviders.Key()), CatalogCacheKeys.LeaguesKey(TestProviders.Key()) };

        _cacheService.ReceivedCalls()
            .Where(call => call.GetMethodInfo().Name == nameof(ICacheService.SetAsync))
            .Select(call => (string)call.GetArguments()[0]!)
            .Should().NotIntersectWith(catalogKeys);
    }

    private void AssertNothingWritten() =>
        _cacheService.ReceivedCalls().Should().NotContain(call => call.GetMethodInfo().Name == nameof(ICacheService.SetAsync));

    private CatalogRefresher CreateRefresher() =>
        new(_catalogClient, _cacheService, new CatalogRefreshSettings(Cooldown), new FixedTimeProvider(Now));

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
