// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Application.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Seeding;

internal sealed class FixturesDatabaseSeeder(FixturesDbContext dbContext)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var providerKey = KnownExternalProviders.TheSportsDb.Key;

        var soccer = await dbContext.Sports
            .SingleOrDefaultAsync(sport =>
                sport.ExternalProviderKey == providerKey &&
                sport.ExternalProviderId == "102",
                cancellationToken);

        if (soccer is null)
        {
            soccer = Sport.Create("Soccer", ExternalProviderRef.Create(providerKey, "102").Value).Value;
            dbContext.Sports.Add(soccer);
        }

        await dbContext.SaveChangesAsync(cancellationToken);


        var soccerLeagues = new[]
        {
            ("English Premier League", "4328"),
            ("English League Championship", "4329"),
            ("Scottish Premier League", "4330"),
            ("German Bundesliga", "4331"),
            ("Italian Serie A", "4332")
        };

        foreach (var (name, providerId) in soccerLeagues)
        {
            var league = await dbContext.Leagues
                .SingleOrDefaultAsync(l =>
                    l.ExternalProviderKey == providerKey &&
                    l.ExternalProviderId == providerId,
                    cancellationToken);

            var shouldMonitor = providerId is not ("4329" or "4330");

            if (league is null)
            {
                league = League.CreateFromProvider(
                    soccer.Id,
                    name,
                    null,
                    ExternalProviderRef.Create(providerKey, providerId).Value,
                    isMonitored: shouldMonitor).Value;
                dbContext.Leagues.Add(league);
            }

            var hasCurrentSeason = await dbContext.Seasons
                .AnyAsync(s => s.LeagueId == league.Id && s.IsCurrent, cancellationToken);

            if (!hasCurrentSeason)
            {
                var season = Season.Create(league.Id, "2026-2027").Value;
                season.MarkAsCurrent();
                dbContext.Seasons.Add(season);
            }
        }

        var motorsport = await dbContext.Sports
            .SingleOrDefaultAsync(sport =>
                sport.ExternalProviderKey == providerKey &&
                sport.ExternalProviderId == "103",
                cancellationToken);

        if (motorsport is null)
        {
            motorsport = Sport.Create("Motorsport", ExternalProviderRef.Create(providerKey, "103").Value).Value;
            dbContext.Sports.Add(motorsport);
        }


        await dbContext.SaveChangesAsync(cancellationToken);
    }
}