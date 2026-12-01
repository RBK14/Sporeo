// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Catalogs.Queries.GetCatalog;

/// <summary>
/// Sport entry returned by the admin catalog query, including nested leagues.
/// </summary>
/// <param name="Id">The local sport identifier when the sport already exists; otherwise <see langword="null"/>.</param>
/// <param name="ProviderId">The sport identifier assigned by the external provider.</param>
/// <param name="ProviderKey">The key of the external provider.</param>
/// <param name="Name">The display name of the sport.</param>
/// <param name="Leagues">The leagues associated with this sport in the provider catalog.</param>
public sealed record CatalogSportReadModel(
    SportId? Id,
    string ProviderId,
    string ProviderKey,
    string Name,
    IReadOnlyList<CatalogLeagueReadModel> Leagues);

/// <summary>
/// League entry nested under a catalog sport read model.
/// </summary>
/// <param name="Id">The local league identifier when the league already exists; otherwise <see langword="null"/>.</param>
/// <param name="ProviderId">The league identifier assigned by the external provider.</param>
/// <param name="ProviderKey">The key of the external provider.</param>
/// <param name="Name">The display name of the league.</param>
/// <param name="IsMonitored">Indicates whether the league is monitored by synchronization processes.</param>
public sealed record CatalogLeagueReadModel(
    LeagueId? Id,
    string ProviderId,
    string ProviderKey,
    string Name,
    bool IsMonitored);
