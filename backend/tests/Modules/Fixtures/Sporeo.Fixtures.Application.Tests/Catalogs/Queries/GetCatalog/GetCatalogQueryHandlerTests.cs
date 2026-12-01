// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Catalogs.Abstractions;
using Sporeo.Fixtures.Application.Catalogs.Common;
using Sporeo.Fixtures.Application.Catalogs.Queries.GetCatalog;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Catalogs.Queries.GetCatalog;

public sealed class GetCatalogQueryHandlerTests
{
    private readonly ILeagueReadStore _leagueReadStore = Substitute.For<ILeagueReadStore>();
    private readonly ISportReadStore _sportReadStore = Substitute.For<ISportReadStore>();
    private readonly ICacheService _cacheService = Substitute.For<ICacheService>();

    public GetCatalogQueryHandlerTests()
    {
        _sportReadStore.GetSportStatusesAsync(Arg.Any<ExternalProviderKey>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, SportId>());
        _leagueReadStore.GetLeagueStatusesAsync(Arg.Any<ExternalProviderKey>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, (LeagueId Id, bool IsMonitored)>());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Handle_WithoutACachedCatalog_ShouldReturnUnavailable(bool sportsCached, bool leaguesCached)
    {
        CacheReturns(
            sportsCached ? [new ExternalProviderSportDto("sport-1", TestProviders.Key(), "Football")] : null,
            leaguesCached ? [new ExternalProviderLeagueDto("league-1", TestProviders.Key(), "Football", "Premier League", "England")] : null);

        var result = await CreateHandler().Handle(new GetCatalogQuery(new PaginationParams(1, 10)), CancellationToken.None);

        result.Error.Should().Be(AppErrors.Catalog.Unavailable);
    }

    [Fact]
    public async Task Handle_WithACachedCatalog_ShouldReturnThePageWithItsLeagues()
    {
        CacheReturns(
            [
                new ExternalProviderSportDto("sport-1", TestProviders.Key(), "Football"),
                new ExternalProviderSportDto("sport-2", TestProviders.Key(), "Basketball")
            ],
            [
                new ExternalProviderLeagueDto("league-1", TestProviders.Key(), "Football", "Premier League", "England"),
                new ExternalProviderLeagueDto("league-2", TestProviders.Key(), "Basketball", "NBA", "USA")
            ]);

        var result = await CreateHandler().Handle(new GetCatalogQuery(new PaginationParams(1, 1)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalCount.Should().Be(2);
        var sport = result.Value.Items.Should().ContainSingle().Subject;
        sport.Name.Should().Be("Football");
        sport.Leagues.Should().ContainSingle().Which.Name.Should().Be("Premier League");
    }

    private void CacheReturns(List<ExternalProviderSportDto>? sports, List<ExternalProviderLeagueDto>? leagues)
    {
        _cacheService.GetAsync<List<ExternalProviderSportDto>>(CatalogCacheKeys.SportsKey(TestProviders.Key()), Arg.Any<CancellationToken>())
            .Returns(sports);
        _cacheService.GetAsync<List<ExternalProviderLeagueDto>>(CatalogCacheKeys.LeaguesKey(TestProviders.Key()), Arg.Any<CancellationToken>())
            .Returns(leagues);
    }

    private GetCatalogQueryHandler CreateHandler() => new(_leagueReadStore, _sportReadStore, _cacheService);
}
