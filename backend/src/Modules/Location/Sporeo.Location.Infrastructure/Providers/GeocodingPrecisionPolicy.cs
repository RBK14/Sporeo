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

    // Google result types that name an area. "natural_feature" is deliberately absent. "route" (a street) is accepted.
    private static readonly FrozenSet<string> GoogleAreaTypes = new[]
    {
        "country",
        "administrative_area_level_1", "administrative_area_level_2", "administrative_area_level_3",
        "administrative_area_level_4", "administrative_area_level_5", "administrative_area_level_6",
        "administrative_area_level_7",
        "locality", "sublocality",
        "sublocality_level_1", "sublocality_level_2", "sublocality_level_3", "sublocality_level_4", "sublocality_level_5",
        "postal_code", "postal_code_prefix", "postal_town",
        "neighborhood", "colloquial_area",
        // "political" never marks a venue, so a result typed only with it is an area too.
        "political"
    }.ToFrozenSet(StringComparer.Ordinal);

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

    /// <summary>
    /// Returns <see langword="true"/> when the Google result is a place rather than an area.
    /// </summary>
    public static bool IsPreciseGoogle(IReadOnlyList<string>? types) =>
        types is null || !types.Any(GoogleAreaTypes.Contains);
}
