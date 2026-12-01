// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json.Serialization;

namespace Sporeo.Location.Infrastructure.Providers.Nominatim;

internal sealed record NominatimResponse(
    [property: JsonPropertyName("lat")] string? Latitude,
    [property: JsonPropertyName("lon")] string? Longitude,
    [property: JsonPropertyName("address")] NominatimAddress? Address,
    [property: JsonPropertyName("class")] string? Class = null,
    [property: JsonPropertyName("type")] string? Type = null,
    [property: JsonPropertyName("addresstype")] string? AddressType = null);

internal sealed record NominatimAddress(
    [property: JsonPropertyName("road")] string? Road,
    [property: JsonPropertyName("city")] string? City,
    [property: JsonPropertyName("town")] string? Town,
    [property: JsonPropertyName("village")] string? Village,
    [property: JsonPropertyName("country")] string? Country);
