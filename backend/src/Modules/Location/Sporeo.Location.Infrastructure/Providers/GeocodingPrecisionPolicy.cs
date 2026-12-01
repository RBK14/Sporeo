// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Collections.Frozen;

namespace Sporeo.Location.Infrastructure.Providers;

/// <summary>
/// Decides whether a geocoding hit locates a place or only an area such as a city, region or country.
/// </summary>
/// <remarks>
/// The decision is made on the type of the result only, never on the returned address. It is a denylist of areas:
/// points of interest, buildings, house addresses and streets are all accepted. A missing type is not a reason to reject.
/// </remarks>
internal static class GeocodingPrecisionPolicy
{
    // Nominatim "addresstype" values that name an administrative or populated area.
    private static readonly FrozenSet<string> NominatimAreaAddressTypes = new[]
    {
        "continent", "country", "state", "region", "province", "state_district", "county", "municipality",
        "city", "town", "village", "hamlet", "borough", "suburb", "quarter", "city_district", "district",
        "neighbourhood", "city_block", "postcode", "island", "archipelago"
    }.ToFrozenSet(StringComparer.Ordinal);

    // Nominatim "class" values that are areas. "place" also holds house and houses, which are precise (see below).
    private static readonly FrozenSet<string> NominatimAreaClasses = new[] { "boundary", "place" }
        .ToFrozenSet(StringComparer.Ordinal);

    // Nominatim "type" values of class "place" that are addresses rather than areas.
    private static readonly FrozenSet<string> NominatimPreciseTypes = new[] { "house", "houses" }
        .ToFrozenSet(StringComparer.Ordinal);

    /// <summary>
    /// Returns <see langword="true"/> when the Nominatim hit is a place rather than an area.
    /// </summary>
    public static bool IsPreciseNominatim(string? @class, string? type, string? addressType)
    {
        if (addressType is not null && NominatimAreaAddressTypes.Contains(addressType))
            return false;

        if (@class is not null && NominatimAreaClasses.Contains(@class))
            return type is not null && NominatimPreciseTypes.Contains(type);

        return true;
    }
}
