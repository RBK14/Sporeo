using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenueDetails;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class VenueAdminReadStore(ISqlConnectionFactory sqlConnectionFactory) : IVenueAdminReadStore
{
    public async Task<PagedResult<AdminVenueListItemReadModel>> GetAdminVenuesAsync(
        AdminVenueFilters filters,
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
            FROM Venues v
            WHERE {whereSql};

            SELECT
                v.Id,
                v.Name,
                v.City,
                v.Country,
                CAST(v.Latitude AS float) AS Latitude,
                CAST(v.Longitude AS float) AS Longitude,
                v.GeocodingStatus,
                v.GeocodingErrorCode,
                v.LastGeocodingAttemptOn,
                v.IsManuallyEdited,
                v.ExternalProviderName,
                v.ExternalProviderId,
                (SELECT COUNT(*) FROM Fixtures f WHERE f.VenueId = v.Id AND f.IsDeleted = 0) AS FixturesCount,
                v.CreatedOn,
                v.ModifiedOn,
                v.IsDeleted,
                v.DeletedOn
            FROM Venues v
            WHERE {whereSql}
            ORDER BY v.Name ASC, v.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var totalCount = await multi.ReadFirstAsync<int>();
        var rows = await multi.ReadAsync<AdminVenueListItemRow>();
        return new PagedResult<AdminVenueListItemReadModel>(rows.Select(MapListItem), totalCount, pagination);
    }

    public async Task<AdminVenueDetailsReadModel?> GetAdminVenueDetailsAsync(
        VenueId venueId,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                v.Id,
                v.Name,
                v.Street,
                v.City,
                v.Country,
                CAST(v.Latitude AS float) AS Latitude,
                CAST(v.Longitude AS float) AS Longitude,
                v.GeocodingStatus,
                v.GeocodingErrorCode,
                v.LastGeocodingAttemptOn,
                v.IsManuallyEdited,
                v.ExternalProviderName,
                v.ExternalProviderId,
                (SELECT COUNT(*) FROM Fixtures f WHERE f.VenueId = v.Id AND f.IsDeleted = 0) AS FixturesCount,
                (SELECT MIN(f.StartDate) FROM Fixtures f
                    WHERE f.VenueId = v.Id AND f.IsDeleted = 0 AND f.StartDate >= @Now) AS NextFixtureStartDate,
                v.CreatedOn,
                v.ModifiedOn,
                v.IsDeleted,
                v.DeletedOn
            FROM Venues v
            WHERE v.Id = @VenueId
            """;

        var row = await connection.QuerySingleOrDefaultAsync<AdminVenueDetailsRow>(
            new CommandDefinition(
                sql,
                new { VenueId = venueId, Now = SystemTimeProvider.Now },
                cancellationToken: cancellationToken));

        return row is null ? null : MapDetails(row);
    }

    private static string BuildWhereSql(AdminVenueFilters filters, DynamicParameters parameters)
    {
        var whereClauses = new List<string> { "1 = 1" };

        if (!filters.IncludeDeleted)
            whereClauses.Add("v.IsDeleted = 0");

        if (filters.HasCoordinates is not null)
            whereClauses.Add(filters.HasCoordinates.Value ? "v.Latitude IS NOT NULL" : "v.Latitude IS NULL");

        if (filters.GeocodingStatuses is { Count: > 0 })
        {
            whereClauses.Add("v.GeocodingStatus IN @GeocodingStatuses");
            parameters.Add("GeocodingStatuses", filters.GeocodingStatuses.Select(status => status.ToString()).ToArray());
        }

        if (filters.IsManuallyEdited is not null)
        {
            whereClauses.Add("v.IsManuallyEdited = @IsManuallyEdited");
            parameters.Add("IsManuallyEdited", filters.IsManuallyEdited.Value);
        }

        if (!string.IsNullOrWhiteSpace(filters.Country))
        {
            whereClauses.Add("v.Country = @Country");
            parameters.Add("Country", filters.Country.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filters.City))
        {
            whereClauses.Add("v.City = @City");
            parameters.Add("City", filters.City.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            whereClauses.Add($"v.Name LIKE @SearchTerm {SqlLikePattern.EscapeClause}");
            parameters.Add("SearchTerm", SqlLikePattern.Contains(filters.SearchTerm.Trim()));
        }

        return string.Join(" AND ", whereClauses);
    }

    private class AdminVenueListItemRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public string? City { get; init; }
        public string? Country { get; init; }
        public double? Latitude { get; init; }
        public double? Longitude { get; init; }
        public GeocodingStatus GeocodingStatus { get; init; }
        public string? GeocodingErrorCode { get; init; }
        public DateTimeOffset? LastGeocodingAttemptOn { get; init; }
        public bool IsManuallyEdited { get; init; }
        public string? ExternalProviderName { get; init; }
        public string? ExternalProviderId { get; init; }
        public int FixturesCount { get; init; }
        public DateTimeOffset CreatedOn { get; init; }
        public DateTimeOffset? ModifiedOn { get; init; }
        public bool IsDeleted { get; init; }
        public DateTimeOffset? DeletedOn { get; init; }
    }

    private sealed class AdminVenueDetailsRow : AdminVenueListItemRow
    {
        public string? Street { get; init; }
        public DateTimeOffset? NextFixtureStartDate { get; init; }
    }

    private static AdminVenueListItemReadModel MapListItem(AdminVenueListItemRow row) =>
        new(
            VenueId.FromValue(row.Id),
            row.Name,
            row.City,
            row.Country,
            row.Latitude,
            row.Longitude,
            row.GeocodingStatus,
            row.GeocodingErrorCode,
            row.LastGeocodingAttemptOn,
            row.IsManuallyEdited,
            SyncStateResolver.Resolve(row.ExternalProviderName, row.IsManuallyEdited),
            ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
            row.FixturesCount,
            new AuditInfoReadModel(row.CreatedOn, row.ModifiedOn, row.IsDeleted, row.DeletedOn));

    private static AdminVenueDetailsReadModel MapDetails(AdminVenueDetailsRow row)
    {
        // Country is required on the owned Address type, so a null country means no address was set.
        AdminVenueAddressReadModel? address = row.Country is null
            ? null
            : new AdminVenueAddressReadModel(row.Street, row.City, row.Country);

        AdminVenueCoordinatesReadModel? coordinates = row.Latitude is null || row.Longitude is null
            ? null
            : new AdminVenueCoordinatesReadModel(row.Latitude.Value, row.Longitude.Value);

        return new AdminVenueDetailsReadModel(
            VenueId.FromValue(row.Id),
            row.Name,
            address,
            coordinates,
            new AdminVenueGeocodingReadModel(row.GeocodingStatus, row.GeocodingErrorCode, row.LastGeocodingAttemptOn),
            ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
            row.IsManuallyEdited,
            SyncStateResolver.Resolve(row.ExternalProviderName, row.IsManuallyEdited),
            row.FixturesCount,
            row.NextFixtureStartDate,
            new AuditInfoReadModel(row.CreatedOn, row.ModifiedOn, row.IsDeleted, row.DeletedOn));
    }
}
