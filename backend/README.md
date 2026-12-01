# Sporeo backend

Modular .NET 10 backend of [Sporeo](../README.md): the catalog of sports, leagues, venues and fixtures, its synchronization with an external provider, geocoding, location search, user accounts and the API gateway. .NET Aspire runs the whole system locally.

## Documentation

| Document | What |
|---|---|
| [Gateway](docs/gateway.md) | Routes, API reference, CORS, limits, health checks, correlation, forwarded headers |
| [Identity](docs/identity.md) | Tokens, sessions, registration, password reset, administrators, account deletion, profile, e-mail |
| [Authentication](docs/authentication.md) | How resource services validate access tokens |
| [Fixtures](docs/fixtures.md) | Provider catalog and the Quartz schema |
| [Location](docs/location.md) | Geocoding and location search |
| [Messaging](docs/messaging.md) | Retries, outbox and inbox, domain events, bus health |
| [Databases](docs/database.md) | Naming, time zones, migrations |
| [Background flow tests](tests/E2E/Sporeo.E2E.Tests/README.md) | End-to-end tests of the synchronization, geocoding and catalog refresh |
| [Provider stubs](tests/E2E/Stubs/README.md) | The end-to-end environment and its data |

## Structure

- `src/BuildingBlocks` — shared domain/application/infrastructure primitives (Result, MediatR behaviors, the event bus with its outbox)
- `src/Modules/Fixtures` — Fixtures bounded context (Api, Application, Domain, Contracts, Infrastructure, Worker, Migrator)
- `src/Modules/Location` — geocoding of venues and location search (Api, Contracts, Core, Infrastructure, Messaging.Contracts, Migrator)
- `src/Modules/Identity` — user accounts, profiles and the tokens other services trust (Api, Contracts, Core, Infrastructure, Messaging.Contracts, Migrator, AdminCli)
- `src/Platform` — the Aspire AppHost (`Sporeo.AppHost`), its variant for the end-to-end tests (`Sporeo.E2E.AppHost`), ServiceDefaults and the API gateway (`Sporeo.Gateway`)
- `tests` — unit and integration tests mirroring the source layout, the end-to-end tests (`E2E`) and shared test infrastructure (`Shared`)

`Sporeo.Identity.Messaging.Contracts` and `Sporeo.Location.Messaging.Contracts` are the only projects of Identity and Location that other services may reference.

### Port naming

Interfaces that Application/Core declares and Infrastructure implements are named after what they do:

| Role | Suffix | Examples |
|---|---|---|
| Operations over a library or an external service | `*Service` | `IAccountService` (ASP.NET Core Identity), `IGeocodingService` (Nominatim) |
| The module's own data | `*Repository` for writes, `*ReadStore` for reads | `ILeagueRepository`, `ILeagueReadStore`, `IUserProfileRepository` |
| One capability | the agent noun of its verb | `IEmailSender`, `ISessionRevoker` |
| An external API | `*Gateway` or `*Client` | `IExternalProviderGateway`, `IExternalProviderCatalogClient` |

## Prerequisites

- .NET 10 SDK, with a trusted development certificate for the Aspire dashboard (`dotnet dev-certs https --trust`)
- Docker, running: the AppHost and the integration tests start containers
- A TheSportsDB key (the public test key is `123`) and a Google Places API key

## Running locally

Commands run from `backend`. Set the four AppHost secrets once:

```bash
dotnet user-secrets set Parameters:postgres-password "<password>" --project src/Platform/Sporeo.AppHost
dotnet user-secrets set Parameters:identity-admin-password "<password>" --project src/Platform/Sporeo.AppHost
dotnet user-secrets set Parameters:thesportsdb-apikey "<key>" --project src/Platform/Sporeo.AppHost
dotnet user-secrets set Parameters:google-places-apikey "<key>" --project src/Platform/Sporeo.AppHost
```

- `postgres-password`: the `postgres` resource, data volume `postgres-data`. An existing volume keeps the password it was created with, so delete the volume to change it.
- `identity-admin-password`: the development administrator `admin@sporeo.local`, seeded by `identity-migrator`. It must meet the password rules (`Identity:Accounts:Password`, by default at least 8 characters with a digit, a lowercase and an uppercase letter), or the migrator fails.
- `google-places-apikey`: needs Places API (New) enabled; restrict it to that API and set a daily quota in Google Cloud, because every location search request is billed.

Then start the full stack:

```bash
dotnet run --project src/Platform/Sporeo.AppHost
```

| Resource | Local address | What |
|---|---|---|
| `gateway` | `http://localhost:5026` | The address the clients use; API reference at `/scalar` |
| `fixtures-api` | `http://localhost:5036` | Fixtures API |
| `location-api` | `http://localhost:5046` | Location API |
| `identity-api` | `http://localhost:5056` | Identity API |
| `fixtures-worker` | – | Scheduled jobs and message consumers |
| `fixtures-migrator`, `location-migrator`, `identity-migrator` | – | One-shot migrations and seed |
| `identity-admin-cli` | – | [Administrator CLI](docs/identity.md#administrators), started by hand |
| `postgres` | see the dashboard | PostgreSQL 18 with PostGIS: `fixtures`, `quartz`, `location`, `identity` |
| `redis`, `rabbitmq`, `mailpit` | see the dashboard | Cache, broker, local mailbox |
| Aspire dashboard | `https://localhost:17151` | Resources, logs, traces |

The migrators run first, then the APIs and the Worker, and last the gateway.

The migrators and the administrator CLI are console applications of their own: they have no endpoints, and the APIs and the Worker only serve. Each is run by one AppHost resource only and no two resources share a port (see the comment in `SporeoTopology.cs`).

## Configuration

Secrets and connection strings belong in user secrets or environment variables (not committed). The AppHost sets them for local runs; other environments set them per service:

| Key | Details |
|---|---|
| `ConnectionStrings:fixtures-db`, `quartz-db`, `location-db`, `identity-db` | PostgreSQL databases |
| `ConnectionStrings:redis`, `ConnectionStrings:rabbitmq` | Cache and broker |
| `Identity:Tokens:Issuer` and, outside Development, `Identity:Tokens:Certificates:*` | [Identity tokens](docs/identity.md#identity-tokens) |
| `Authentication:Jwt:Authority` | Required by the Fixtures API and the gateway, see [Authentication](docs/authentication.md) |
| `Email:Smtp:*`, `Identity:Frontend:BaseUrl` | [E-mail](docs/identity.md#e-mail) |
| `ForwardedHeaders:KnownProxies`, `ForwardedHeaders:KnownNetworks` | Trusted proxies of the gateway and of the Identity and Location APIs, see [Forwarded headers](docs/gateway.md#forwarded-headers) |
| `Cors:AllowedOrigins`, `Limits:*`, `RateLimiting:*` | The gateway, see [CORS and limits](docs/gateway.md#cors-and-limits) and [Rate limiting](docs/gateway.md#rate-limiting) |
| `ExternalProviders:TheSportsDb:ApiKey` | Required by the Fixtures Worker only, see [Admin catalog](docs/fixtures.md#admin-catalog) |
| `Search:Google:ApiKey` | Required: the Location API does not start without it |
| `Geocoding:Nominatim:UserAgent`, `Geocoding:Wikidata:UserAgent` | Optional, with working defaults: the identifying User-Agent both providers require (the Nominatim usage policy and the Wikimedia User-Agent policy). It must name a contact; placeholders such as `example.com` are rejected at startup, and Wikimedia limits or rejects (`403`) clients without one. Neither provider needs an API key; both get one request at a time, at least one second apart |

## Tests

```bash
dotnet restore Sporeo.slnx
dotnet build Sporeo.slnx
dotnet test Sporeo.slnx
```

The Fixtures, Location and Identity integration tests run on PostgreSQL with PostGIS. Each test run starts a `postgis/postgis:18-3.6-alpine` container through Testcontainers (`tests/Shared/Sporeo.Testing`, `Postgres` folder), the same image as the AppHost and the same major version as production, so Docker must be running for them (CI runners have Docker).

Locally the solution run includes the [end-to-end tests](tests/E2E/Sporeo.E2E.Tests/README.md), which start the whole system; on CI (`CI=true`) they are only built. The [Backend CI](../.github/workflows/backend-ci.yml) workflow builds and tests the solution on every push and pull request that touches the backend.

## Health endpoints

- `GET /alive` — liveness (self check)
- `GET /health` — readiness (includes the Nominatim check when Location Infrastructure is registered; each upstream check reuses its last result for 60 seconds, so frequent probes do not add traffic to the rate-limited APIs). The Fixtures API has no TheSportsDB check: only the Fixtures worker, which has no HTTP endpoints, registers the integration and its `thesportsdb` check. That check requests `all_sports.php` with the configured key, so `Degraded` means that TheSportsDB is down or rejects the key (`403`). The old test key `3` no longer works; use `123` or a premium key.
- `GET /health/bus` — connection to the message broker, outside readiness; a service without a bus reports healthy

The gateway probes `/health` of each service; its own `/health` reports the clusters without an available destination (see [Health and observability](docs/gateway.md#health-and-observability)).

## Docker

See Dockerfiles under `src/Platform/Sporeo.Gateway`, `src/Modules/Fixtures/Sporeo.Fixtures.Api`, `src/Modules/Fixtures/Sporeo.Fixtures.Worker`, `src/Modules/Fixtures/Sporeo.Fixtures.Migrator`, `src/Modules/Location/Sporeo.Location.Api`, `src/Modules/Location/Sporeo.Location.Migrator`, `src/Modules/Identity/Sporeo.Identity.Api`, `src/Modules/Identity/Sporeo.Identity.Migrator` and `src/Modules/Identity/Sporeo.Identity.AdminCli`. Build them from the `backend` directory. The migrators run once before each deployment and exit; the CLI runs on demand.
