using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class LeagueAdminReadStore(ISqlConnectionFactory sqlConnectionFactory) : ILeagueAdminReadStore
{
    public async Task<PagedResult<AdminLeagueListItemReadModel>> GetAdminLeaguesAsync(
        AdminLeagueFilters filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        var parameters = new DynamicParameters();
        parameters.Add("Offset", pagination.Offset);
        parameters.Add("PageSize", pagination.PageSize);

        var whereSql = BuildWhereSql(filters, parameters);

        var sql = $"""
            SELECT COUNT(*)
            FROM leagues l
            WHERE {whereSql};

            SELECT
                l.Id,
                l.Name,
                l.Country,
                s.Id AS SportId,
                s.Name AS SportName,
                l.ExternalProviderName,
                l.ExternalProviderId,
                l.IsMonitored,
                l.IsManuallyEdited,
                cur.Name AS CurrentSeasonName,
                (SELECT COUNT(*) FROM seasons sc WHERE sc.LeagueId = l.Id AND sc.IsDeleted = 0) AS SeasonsCount,
                l.CreatedOn,
                l.ModifiedOn,
                l.IsDeleted,
                l.DeletedOn
            FROM leagues l
            INNER JOIN sports s ON l.SportId = s.Id
            OUTER APPLY (
                SELECT TOP (1) sea.Name
                FROM seasons sea
                WHERE sea.LeagueId = l.Id AND sea.IsCurrent = 1 AND sea.IsDeleted = 0
                ORDER BY sea.CreatedOn DESC
            ) cur
            WHERE {whereSql}
            ORDER BY s.Name ASC, l.Name ASC, l.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var totalCount = await multi.ReadFirstAsync<int>();
        var rows = await multi.ReadAsync<AdminLeagueListItemRow>();
        return new PagedResult<AdminLeagueListItemReadModel>(rows.Select(MapListItem), totalCount, pagination);
    }

    public async Task<AdminLeagueDetailsReadModel?> GetAdminLeagueDetailsAsync(
        LeagueId leagueId,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                l.Id,
                l.Name,
                l.Country,
                s.Id AS SportId,
                s.Name AS SportName,
                s.IsDeleted AS SportIsDeleted,
                l.ExternalProviderName,
                l.ExternalProviderId,
                l.IsMonitored,
                l.IsManuallyEdited,
                l.CreatedOn,
                l.ModifiedOn,
                l.IsDeleted,
                l.DeletedOn
            FROM leagues l
            INNER JOIN sports s ON l.SportId = s.Id
            WHERE l.Id = @LeagueId;

            SELECT
                sea.Id,
                sea.Name,
                sea.IsCurrent,
                sea.ExternalProviderName,
                sea.ExternalProviderId,
                (SELECT COUNT(*) FROM fixtures f WHERE f.SeasonId = sea.Id AND f.IsDeleted = 0) AS FixturesCount,
                sea.CreatedOn,
                sea.ModifiedOn,
                sea.IsDeleted,
                sea.DeletedOn
            FROM seasons sea
            WHERE sea.LeagueId = @LeagueId
            ORDER BY sea.IsCurrent DESC, sea.CreatedOn DESC, sea.Id ASC;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, new { LeagueId = leagueId }, cancellationToken: cancellationToken));

        var league = await multi.ReadSingleOrDefaultAsync<AdminLeagueDetailsRow>();
        if (league is null)
            return null;

        var seasons = await multi.ReadAsync<AdminLeagueSeasonRow>();
        return MapDetails(league, seasons);
    }

    private static string BuildWhereSql(AdminLeagueFilters filters, DynamicParameters parameters)
    {
        var whereClauses = new List<string> { "1 = 1" };

        if (!filters.IncludeDeleted)
            whereClauses.Add("l.IsDeleted = 0");

        if (filters.SportId is not null)
        {
            whereClauses.Add("l.SportId = @SportId");
            parameters.Add("SportId", filters.SportId);
        }

        if (filters.IsMonitored is not null)
        {
            whereClauses.Add("l.IsMonitored = @IsMonitored");
            parameters.Add("IsMonitored", filters.IsMonitored.Value);
        }

        if (filters.IsManuallyEdited is not null)
        {
            whereClauses.Add("l.IsManuallyEdited = @IsManuallyEdited");
            parameters.Add("IsManuallyEdited", filters.IsManuallyEdited.Value);
        }

        if (!string.IsNullOrWhiteSpace(filters.ExternalProviderName))
        {
            whereClauses.Add($"l.ExternalProviderName LIKE @ExternalProviderName {SqlLikePattern.EscapeClause}");
            parameters.Add("ExternalProviderName", SqlLikePattern.Contains(filters.ExternalProviderName.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            whereClauses.Add($"l.Name LIKE @SearchTerm {SqlLikePattern.EscapeClause}");
            parameters.Add("SearchTerm", SqlLikePattern.Contains(filters.SearchTerm.Trim()));
        }

        return string.Join(" AND ", whereClauses);
    }

    private sealed class AdminLeagueListItemRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public string? Country { get; init; }
        public Guid SportId { get; init; }
        public string SportName { get; init; } = null!;
        public string? ExternalProviderName { get; init; }
        public string? ExternalProviderId { get; init; }
        public bool IsMonitored { get; init; }
        public bool IsManuallyEdited { get; init; }
        public string? CurrentSeasonName { get; init; }
        public int SeasonsCount { get; init; }
        public DateTimeOffset CreatedOn { get; init; }
        public DateTimeOffset? ModifiedOn { get; init; }
        public bool IsDeleted { get; init; }
        public DateTimeOffset? DeletedOn { get; init; }
    }

    private sealed class AdminLeagueDetailsRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public string? Country { get; init; }
        public Guid SportId { get; init; }
        public string SportName { get; init; } = null!;
        public bool SportIsDeleted { get; init; }
        public string? ExternalProviderName { get; init; }
        public string? ExternalProviderId { get; init; }
        public bool IsMonitored { get; init; }
        public bool IsManuallyEdited { get; init; }
        public DateTimeOffset CreatedOn { get; init; }
        public DateTimeOffset? ModifiedOn { get; init; }
        public bool IsDeleted { get; init; }
        public DateTimeOffset? DeletedOn { get; init; }
    }

    private sealed class AdminLeagueSeasonRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public bool IsCurrent { get; init; }
        public string? ExternalProviderName { get; init; }
        public string? ExternalProviderId { get; init; }
        public int FixturesCount { get; init; }
        public DateTimeOffset CreatedOn { get; init; }
        public DateTimeOffset? ModifiedOn { get; init; }
        public bool IsDeleted { get; init; }
        public DateTimeOffset? DeletedOn { get; init; }
    }

    private static AdminLeagueListItemReadModel MapListItem(AdminLeagueListItemRow row) =>
        new(
            LeagueId.FromValue(row.Id),
            row.Name,
            row.Country,
            SportId.FromValue(row.SportId),
            row.SportName,
            ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
            row.IsMonitored,
            row.IsManuallyEdited,
            SyncStateResolver.Resolve(row.ExternalProviderName, row.IsManuallyEdited),
            row.CurrentSeasonName,
            row.SeasonsCount,
            new AuditInfoReadModel(row.CreatedOn, row.ModifiedOn, row.IsDeleted, row.DeletedOn));

    private static AdminLeagueDetailsReadModel MapDetails(
        AdminLeagueDetailsRow row,
        IEnumerable<AdminLeagueSeasonRow> seasons) =>
        new(
            LeagueId.FromValue(row.Id),
            row.Name,
            row.Country,
            new AdminLeagueSportReadModel(SportId.FromValue(row.SportId), row.SportName, row.SportIsDeleted),
            ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
            row.IsMonitored,
            row.IsManuallyEdited,
            SyncStateResolver.Resolve(row.ExternalProviderName, row.IsManuallyEdited),
            new AuditInfoReadModel(row.CreatedOn, row.ModifiedOn, row.IsDeleted, row.DeletedOn),
            seasons
                .Select(season => new AdminLeagueSeasonReadModel(
                    SeasonId.FromValue(season.Id),
                    season.Name,
                    season.IsCurrent,
                    ExternalProviderReadModel.From(season.ExternalProviderName, season.ExternalProviderId),
                    season.FixturesCount,
                    new AuditInfoReadModel(season.CreatedOn, season.ModifiedOn, season.IsDeleted, season.DeletedOn)))
                .ToList());
}
