// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Dapper;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal static class FixtureFilterSql
{
    public static void Append(
        List<string> whereClauses,
        DynamicParameters parameters,
        FixtureFilters filters)
    {
        if (filters.SportId is not null)
        {
            whereClauses.Add("f.sport_id = @SportId");
            parameters.Add("SportId", filters.SportId);
        }

        if (filters.LeagueId is not null)
        {
            whereClauses.Add("f.league_id = @LeagueId");
            parameters.Add("LeagueId", filters.LeagueId);
        }

        if (filters.DateFrom.HasValue)
        {
            whereClauses.Add("f.start_date >= @DateFrom");
            parameters.Add("DateFrom", filters.DateFrom.Value);
        }

        if (filters.DateTo.HasValue)
        {
            whereClauses.Add("f.start_date <= @DateTo");
            parameters.Add("DateTo", filters.DateTo.Value);
        }

        if (filters.Statuses is { Count: > 0 })
        {
            whereClauses.Add("f.status = ANY(@Statuses)");
            parameters.Add("Statuses", filters.Statuses.Select(status => status.ToString()).ToArray());
        }
    }
}
