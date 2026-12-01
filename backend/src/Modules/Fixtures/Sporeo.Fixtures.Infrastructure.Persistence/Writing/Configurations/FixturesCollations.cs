// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Configurations;

/// <summary>
/// The collations of the Fixtures text columns.
/// </summary>
internal static class FixturesCollations
{
    // Linguistic ordering of names (basketball, Football, Tennis), the order SQL Server's CI_AS collation gave,
    // independent of the default collation of the server. It is deterministic: equality stays case-sensitive,
    // and the admin search is case-insensitive only through ILIKE in the read stores.
    public const string Name = "und-x-icu";
}
