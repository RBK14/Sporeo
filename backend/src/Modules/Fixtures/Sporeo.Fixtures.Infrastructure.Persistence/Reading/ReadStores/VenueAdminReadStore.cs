// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
            SELECT COUNT(*)::int
            FROM venues v
            WHERE {whereSql};

            SELECT
                v.id,
                v.name,
                v.city,
                v.country,
                v.latitude::double precision AS latitude,
                v.longitude::double precision AS longitude,
                v.geocoding_status,
                v.geocoding_error_code,
                v.last_geocoding_attempt_on,
                v.is_manually_edited,
                v.external_provider_key AS external_provider_name,
                v.external_provider_id,
                (SELECT COUNT(*)::int FROM fixtures f WHERE f.venue_id = v.id AND NOT f.is_deleted) AS fixtures_count,
                v.created_on,
                v.modified_on,
                v.is_deleted,
                v.deleted_on
            FROM venues v
            WHERE {whereSql}
            ORDER BY v.name ASC, v.id ASC
            LIMIT @PageSize OFFSET @Offset;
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
                v.id,
                v.name,
                v.street,
                v.city,
                v.country,
                v.latitude::double precision AS latitude,
                v.longitude::double precision AS longitude,
                v.geocoding_status,
                v.geocoding_error_code,
                v.last_geocoding_attempt_on,
                v.is_manually_edited,
                v.external_provider_key AS external_provider_name,
                v.external_provider_id,
                (SELECT COUNT(*)::int FROM fixtures f WHERE f.venue_id = v.id AND NOT f.is_deleted) AS fixtures_count,
                (SELECT MIN(f.start_date) FROM fixtures f
                    WHERE f.venue_id = v.id AND NOT f.is_deleted AND f.start_date >= @Now) AS next_fixture_start_date,
                v.created_on,
                v.modified_on,
                v.is_deleted,
                v.deleted_on
            FROM venues v
            WHERE v.id = @VenueId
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
            whereClauses.Add("NOT v.is_deleted");

        if (filters.HasCoordinates is not null)
            whereClauses.Add(filters.HasCoordinates.Value ? "v.latitude IS NOT NULL" : "v.latitude IS NULL");

        if (filters.GeocodingStatuses is { Count: > 0 })
        {
            whereClauses.Add("v.geocoding_status = ANY(@GeocodingStatuses)");
            parameters.Add("GeocodingStatuses", filters.GeocodingStatuses.Select(status => status.ToString()).ToArray());
        }

        if (filters.IsManuallyEdited is not null)
        {
            whereClauses.Add("v.is_manually_edited = @IsManuallyEdited");
            parameters.Add("IsManuallyEdited", filters.IsManuallyEdited.Value);
        }

        if (!string.IsNullOrWhiteSpace(filters.Country))
        {
            whereClauses.Add("v.country = @Country");
            parameters.Add("Country", filters.Country.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filters.City))
        {
            whereClauses.Add("v.city = @City");
            parameters.Add("City", filters.City.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            whereClauses.Add($"v.name ILIKE @SearchTerm {SqlLikePattern.EscapeClause}");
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
