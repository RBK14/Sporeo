# Sporeo Backend

Modular .NET 10 backend for Sporeo fixtures: catalog administration, fixture queries, external provider sync, and Aspire orchestration.

## Structure

- `src/BuildingBlocks` — shared domain/application/infrastructure primitives (Result, MediatR behaviors, outbox)
- `src/Modules/Fixtures` — Fixtures bounded context (Api, Application, Domain, Contracts, Infrastructure, Worker)
- `src/Modules/Location` — Location service: geocoding through Nominatim with a fallback to the Google Geocoding API when Nominatim cannot locate a venue, and one Redis cache shared by both providers (Api, Core, Infrastructure, Messaging.Contracts). The Fixtures Worker sends it `GeocodeVenueIntegrationCommand` over RabbitMQ (MassTransit) and receives the outcome as an integration event. Those messages live in `Sporeo.Location.Messaging.Contracts`, the only Location project other services may reference; the Location inbox and outbox live in the `Location` database.
- `src/Modules/Identity` — Identity service: user accounts and the tokens other services trust (Api, Contracts, Core, Infrastructure, Messaging.Contracts). Its tables live in the `identity` schema of the `Identity` database, together with their own EF migrations history. `Sporeo.Identity.Messaging.Contracts` is the only Identity project other services may reference.
- `src/Platform` — Aspire AppHost and ServiceDefaults
- `tests` — unit and integration tests mirroring the source layout

## Prerequisites

- .NET 10 SDK
- Docker (optional, for Aspire + SQL Server/Redis/RabbitMQ)
- SQL Server LocalDB (only for the `*SqlServerTests` integration tests)

## Local development

```bash
cd backend
dotnet restore Sporeo.slnx
dotnet build Sporeo.slnx
dotnet test Sporeo.slnx --filter "FullyQualifiedName!~Infrastructure.Persistence.Tests&FullyQualifiedName!~SqlServerTests"
```

Run the full stack with Aspire:

```bash
cd backend/src/Platform/Sporeo.AppHost
dotnet run
```

The AppHost starts SQL Server, Redis, RabbitMQ, the one-shot Fixtures, Location and Identity migration tasks (`--migrate`), then the Identity API, the Location API and the Fixtures API and Worker.

## Configuration

Secrets and connection strings belong in user secrets or environment variables (not committed). Typical keys:

- `ConnectionStrings:fixtures-db`
- `ConnectionStrings:quartz-db`
- `ConnectionStrings:location-db`
- `ConnectionStrings:identity-db`
- `ConnectionStrings:redis`
- `ConnectionStrings:rabbitmq`
- `ExternalProviders:TheSportsDb:ApiKey`
- `Geocoding:Google:ApiKey` — required: the Location API does not start without it. The AppHost passes the `google-geocoding-apikey` secret parameter.
- `Parameters:identity-admin-password` (AppHost user secret) — password of the development administrator `admin@sporeo.local`, seeded by `identity-migration-task`. It must meet the password rules (`Identity:Accounts:Password`, by default at least 8 characters with a digit, a lowercase and an uppercase letter), or the migration task fails: `dotnet user-secrets set Parameters:identity-admin-password "<password>" --project src/Platform/Sporeo.AppHost`.
- `Search:Google:ApiKey` — required: the Location API does not start without it. The AppHost passes the `google-places-apikey` secret parameter. The key needs Places API (New) enabled; restrict it to that API and set a daily quota in Google Cloud, because every location search request is billed.

The location search endpoints (`api/v1/locations/*`) are public, so each client IP is limited separately (`Search:RateLimiting`, by default 30 suggestion requests per 10 seconds and 10 details requests per minute) and gets `429` with `Retry-After` above the limit. Behind a reverse proxy, forwarded headers must be configured first, or all clients share one limit.

Identity `--migrate` always seeds the `Admin` and `User` roles. The administrator account (`Identity:Seed`) is seeded only when the AppHost runs locally; an existing account is never changed, so its password and roles survive later migrations. The service refuses to start with `Identity:Seed:Enabled` outside Development: on other environments the first administrator is created with the service CLI. Failed sign-ins lock an account for 15 minutes after 5 attempts (`Identity:Accounts:Lockout`).

Consumers of integration messages retry failures in memory and then redeliver them through the broker with growing delays (`EventBus:Retry`); a message that still fails is moved to the `_error` queue of its endpoint. Delayed redeliveries require the `rabbitmq_delayed_message_exchange` plugin on the broker. The AppHost uses the `masstransit/rabbitmq` image, which ships it.

## Health endpoints

- `GET /alive` — liveness (self check)
- `GET /health` — readiness (includes the TheSportsDB check when Fixtures Integration is registered and the Nominatim check when Location Infrastructure is registered; each upstream check reuses its last result for 60 seconds, so frequent probes do not add traffic to the rate-limited APIs)

## Docker

See Dockerfiles under `src/Modules/Fixtures/Sporeo.Fixtures.Api`, `src/Modules/Fixtures/Sporeo.Fixtures.Worker`, `src/Modules/Location/Sporeo.Location.Api` and `src/Modules/Identity/Sporeo.Identity.Api`.
