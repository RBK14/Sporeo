# Location

[Backend README](../README.md)

## Geocoding

Location geocodes venues through Nominatim with a fallback to Wikidata (CC0) when Nominatim cannot locate a venue (a sports venue item with a coordinate location; a Wikidata hit gives coordinates only and keeps the venue address from the fixture provider). Both providers share one Redis cache.

The Fixtures Worker sends `GeocodeVenueIntegrationCommand` over RabbitMQ (MassTransit) and receives the outcome as an integration event. Those messages live in `Sporeo.Location.Messaging.Contracts`, the only Location project other services may reference; the Location inbox and outbox live in the `location` database on PostgreSQL.

## Location search

The location search endpoints (`api/v1/locations/*`) are public, so each client IP is limited separately (`Search:RateLimiting`, by default 30 suggestion requests per 10 seconds and 10 details requests per minute) and gets `429` with `Retry-After` above the limit. Behind the gateway the limit counts the real client only when the gateway is a trusted proxy of the service (see [Forwarded headers](gateway.md#forwarded-headers)); otherwise all clients share one limit.
