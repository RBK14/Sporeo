namespace Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;

/// <summary>
/// Optional filters applied when administrators list sports.
/// </summary>
/// <param name="ExternalProviderName">When set, only sports whose provider name contains this text are returned.</param>
/// <param name="IncludeDeleted">When <see langword="true"/>, soft-deleted sports are included.</param>
/// <param name="SearchTerm">When set, only sports whose name contains this text are returned.</param>
public sealed record AdminSportFilters(
    string? ExternalProviderName = null,
    bool IncludeDeleted = false,
    string? SearchTerm = null);
