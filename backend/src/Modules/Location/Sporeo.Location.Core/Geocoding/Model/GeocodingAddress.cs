// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Core.Geocoding.Model;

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
    /// Creates a <see cref="GeocodingAddress"/> from the specified components.
    /// </summary>
    /// <param name="street">The street name and number, or <see langword="null"/> when not provided.</param>
    /// <param name="city">The city name, or <see langword="null"/> when not provided.</param>
    /// <param name="country">The country name.</param>
    /// <returns>
    /// The address, or <see langword="null"/> when the country is missing or whitespace, or a provided street or city is whitespace.
    /// </returns>
    public static GeocodingAddress? TryCreate(string? street, string? city, string? country)
    {
        if (street is not null && string.IsNullOrWhiteSpace(street))
            return null;

        if (city is not null && string.IsNullOrWhiteSpace(city))
            return null;

        if (string.IsNullOrWhiteSpace(country))
            return null;

        return new GeocodingAddress(street, city, country);
    }
}
