using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Common;

namespace Sporeo.Location.Core.Model;

/// <summary>
/// Represents a postal address returned by the geocoding service, composed of an optional street,
/// optional city, and required country.
/// </summary>
public sealed record GeocodingAddress
{
    /// <summary>
    /// Gets the street name and number, if specified.
    /// </summary>
    public string? Street { get; }

    /// <summary>
    /// Gets the city name, if specified.
    /// </summary>
    public string? City { get; }

    /// <summary>
    /// Gets the country name.
    /// </summary>
    public string Country { get; }

    private GeocodingAddress(string? street, string? city, string country)
    {
        Street = street;
        City = city;
        Country = country;
    }

    /// <summary>
    /// Creates a validated <see cref="GeocodingAddress"/> from the specified components.
    /// </summary>
    /// <param name="street">The street name and number, or <see langword="null"/> when not provided.</param>
    /// <param name="city">The city name, or <see langword="null"/> when not provided.</param>
    /// <param name="country">The country name.</param>
    /// <returns>A successful result containing the address, or a failure when a provided component is empty or whitespace.</returns>
    public static Result<GeocodingAddress> Create(string? street, string? city, string country)
    {
        if (street is not null && string.IsNullOrWhiteSpace(street))
            return Result.Failure<GeocodingAddress>(Errors.GeocodingAddress.EmptyStreet);

        if (city is not null && string.IsNullOrWhiteSpace(city))
            return Result.Failure<GeocodingAddress>(Errors.GeocodingAddress.EmptyCity);

        if (string.IsNullOrWhiteSpace(country))
            return Result.Failure<GeocodingAddress>(Errors.GeocodingAddress.EmptyCountry);

        return new GeocodingAddress(street, city, country);
    }
}
