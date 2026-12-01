// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Fixtures.Requests;

/// <summary>
/// Query parameters for searching fixtures in the administration panel.
/// </summary>
/// <param name="PageNumber">1-based page index. Defaults to 1.</param>
/// <param name="PageSize">Number of fixtures returned per page. Defaults to 10.</param>
/// <param name="SportId">When set, only fixtures for the specified sport are returned.</param>
/// <param name="LeagueId">When set, only fixtures for the specified league are returned.</param>
/// <param name="SeasonId">When set, only fixtures for the specified season are returned.</param>
/// <param name="VenueId">When set, only fixtures at the specified venue are returned.</param>
/// <param name="DateFrom">When set, only fixtures that start on or after this instant are returned.</param>
/// <param name="DateTo">When set, only fixtures that start on or before this instant are returned.</param>
/// <param name="Statuses">When non-empty, only fixtures in one of the specified statuses are returned (Scheduled, Live, Postponed, Cancelled, Finished, Unknown). Accepts repeated parameters and comma-separated lists.</param>
/// <param name="ProviderKey">When set, only fixtures of the provider with this key are returned (exact match; see <c>GET /api/v1/admin/providers</c>).</param>
/// <param name="ProviderId">When set, only the fixture with the specified provider identifier is returned. Requires <paramref name="ProviderKey"/>.</param>
/// <param name="IsManuallyEdited">When set, only fixtures with the matching manual-edit flag are returned.</param>
/// <param name="IncludeDeleted">When <see langword="true"/>, soft-deleted fixtures are included. Defaults to <see langword="false"/>.</param>
/// <param name="SearchTerm">When set, only fixtures whose name contains this text are returned.</param>
/// <param name="SyncStates">When non-empty, only fixtures in one of the specified synchronization states are returned (Synced, ManuallyLocked, LocalOnly). <c>LocalOnly</c> selects fixtures without a provider. Accepts repeated parameters and comma-separated lists.</param>
public sealed record GetAdminFixturesRequest(
    int PageNumber = 1,
    int PageSize = 10,
    Guid? SportId = null,
    Guid? LeagueId = null,
    Guid? SeasonId = null,
    Guid? VenueId = null,
    DateTimeOffset? DateFrom = null,
    DateTimeOffset? DateTo = null,
    string[]? Statuses = null,
    string? ProviderKey = null,
    string? ProviderId = null,
    bool? IsManuallyEdited = null,
    bool IncludeDeleted = false,
    string? SearchTerm = null,
    string[]? SyncStates = null);
