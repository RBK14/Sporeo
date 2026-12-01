// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Sports.Queries.GetActiveSports;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

/// <summary>
/// Keeps the linguistic ordering (ICU) and the case-insensitive ILIKE search of the name columns, the behaviour the
/// SQL Server collation gave them.
/// </summary>
[Collection(FixturesPostgresCollection.Name)]
public sealed class CollationAndSearchPostgresTests
{
    private const string DatabaseName = "sporeo_fixtures_collation_tests";

    [Fact]
    public async Task SportNames_ShouldBeOrderedCaseInsensitively_InAdminListAndActiveSports()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_order");
        await AddSportsAsync(provider, "Tennis", "basketball", "Football");
        await MonitorALeagueOfEachSportAsync(provider);
        var sender = provider.GetRequiredService<ISender>();
        string[] expected = ["basketball", "Football", "Tennis"];

        var admin = await sender.Send(new GetAdminSportsQuery(new PaginationParams(1, 100), new AdminSportFilters()));
        admin.IsSuccess.Should().BeTrue();
        admin.Value.Items.Select(item => item.Name).Where(expected.Contains).Distinct().Should().Equal(expected);

        var active = await sender.Send(new GetActiveSportsQuery());
        active.IsSuccess.Should().BeTrue();
        active.Value.Select(item => item.Name).Where(expected.Contains).Distinct().Should().Equal(expected);
    }

    [Fact]
    public async Task AdminSearch_ShouldBeCaseInsensitive_AndTreatWildcardsAndBracketsLiterally()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_search");
        await AddSportsAsync(provider, "Beach Football", "50% Sport", "500 Sport", "snake_case", "snakeXcase", "[bracket] sport", "b sport");
        var sender = provider.GetRequiredService<ISender>();

        async Task<string[]> SearchAsync(string term)
        {
            var result = await sender.Send(new GetAdminSportsQuery(
                new PaginationParams(1, 100),
                new AdminSportFilters(SearchTerm: term)));
            result.IsSuccess.Should().BeTrue();
            return result.Value.Items.Select(item => item.Name).ToArray();
        }

        (await SearchAsync("FOOTBALL")).Should().Equal("Beach Football");
        (await SearchAsync("beach football")).Should().Equal("Beach Football");
        (await SearchAsync("%")).Should().Equal("50% Sport");
        (await SearchAsync("0%")).Should().Equal("50% Sport");
        (await SearchAsync("_")).Should().Equal("snake_case");
        (await SearchAsync("e_c")).Should().Equal("snake_case");
        (await SearchAsync("[bracket]")).Should().Equal("[bracket] sport");
        (await SearchAsync("[b")).Should().Equal("[bracket] sport");
    }

    // The active sports are the ones with a monitored league.
    private static async Task MonitorALeagueOfEachSportAsync(ServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        foreach (var sport in await db.Sports.ToListAsync())
        {
            var league = League.CreateFromProvider(
                sport.Id, $"{sport.Name} League", "World", TestProviders.Ref($"league-{sport.Id.Value:N}")).Value;
            league.ChangeMonitoringStatus(true).IsSuccess.Should().BeTrue();
            db.Add(league);
        }

        await db.SaveChangesAsync();
    }

    private static async Task AddSportsAsync(ServiceProvider provider, params string[] names)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        db.AddRange(names.Select(name => Sport.Create(name).Value));
        await db.SaveChangesAsync();
    }
}
