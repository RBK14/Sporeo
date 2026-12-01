// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sporeo.Location.Infrastructure.Providers.Wikidata;

// Response of api.php?action=query&list=search.
internal sealed record WikidataSearchResponse(
    [property: JsonPropertyName("query")] WikidataSearchQuery? Query,
    [property: JsonPropertyName("error")] WikidataApiError? Error = null);

internal sealed record WikidataSearchQuery(
    [property: JsonPropertyName("search")] IReadOnlyList<WikidataSearchHit>? Search);

// The title of a hit in the item namespace is the item id, for example "Q483110".
internal sealed record WikidataSearchHit(
    [property: JsonPropertyName("title")] string? Title);

// Response of api.php?action=wbgetentities, keyed by item id.
internal sealed record WikidataEntitiesResponse(
    [property: JsonPropertyName("entities")] IReadOnlyDictionary<string, WikidataEntity>? Entities,
    [property: JsonPropertyName("error")] WikidataApiError? Error = null);

internal sealed record WikidataEntity(
    [property: JsonPropertyName("labels")] IReadOnlyDictionary<string, WikidataTerm>? Labels,
    [property: JsonPropertyName("descriptions")] IReadOnlyDictionary<string, WikidataTerm>? Descriptions,
    [property: JsonPropertyName("claims")] IReadOnlyDictionary<string, IReadOnlyList<WikidataClaim>>? Claims);

internal sealed record WikidataTerm(
    [property: JsonPropertyName("value")] string? Value);

internal sealed record WikidataClaim(
    [property: JsonPropertyName("mainsnak")] WikidataSnak? MainSnak);

// A snak of type "somevalue" or "novalue" carries no datavalue.
internal sealed record WikidataSnak(
    [property: JsonPropertyName("datavalue")] WikidataDataValue? DataValue);

// The shape of the value depends on the property: {latitude, longitude, ...} for P625, {id, ...} for P31.
internal sealed record WikidataDataValue(
    [property: JsonPropertyName("value")] JsonElement Value);

// The MediaWiki error object; it may arrive with HTTP 200 (for example "ratelimited" or "maxlag").
internal sealed record WikidataApiError(
    [property: JsonPropertyName("code")] string? Code,
    [property: JsonPropertyName("info")] string? Info);
