// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Domain.Common;

/// <summary>
/// Maximum lengths of text values in the fixtures bounded context.
/// Shared by the persistence mapping and the command validators, so input is rejected before the database would.
/// </summary>
public static class FieldLengths
{
    /// <summary>
    /// Maximum length of a fixture name.
    /// </summary>
    public const int FixtureName = 200;

    /// <summary>
    /// Maximum length of a league name.
    /// </summary>
    public const int LeagueName = 200;

    /// <summary>
    /// Maximum length of a venue name.
    /// </summary>
    public const int VenueName = 200;

    /// <summary>
    /// Maximum length of a sport name.
    /// </summary>
    public const int SportName = 100;

    /// <summary>
    /// Maximum length of a season name.
    /// </summary>
    public const int SeasonName = 100;

    /// <summary>
    /// Maximum length of a country name, for leagues and venue addresses.
    /// </summary>
    public const int Country = 100;

    /// <summary>
    /// Maximum length of a venue address city.
    /// </summary>
    public const int City = 100;

    /// <summary>
    /// Maximum length of a venue address street.
    /// </summary>
    public const int Street = 200;

    /// <summary>
    /// Maximum length of an external provider key.
    /// </summary>
    public const int ProviderKey = 100;

    /// <summary>
    /// Maximum length of an identifier assigned by an external provider.
    /// </summary>
    public const int ProviderId = 100;
}
