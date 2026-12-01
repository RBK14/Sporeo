# Sporeo

Sporeo helps people find sports events nearby or at any other place. Fixtures are collected from an external provider,
their venues are placed on the map, and users browse them in a mobile app.

This repository contains the source code of the system developed as an engineering thesis by Maciej Rybka.

## Features

- **Mobile app:** fixtures around the user or around a searched location, on a map and as a list; filters by sport,
  league, date and distance; fixture and venue details with navigation to the venue; user accounts.
- **Admin panel:** the provider catalog and the monitored leagues, and the management of leagues, fixtures and venues.
- **In the background:** short-term and long-term synchronization of fixtures, geocoding of venues and refreshing of
  the provider catalog.

## Architecture

```mermaid
%%{init: {"flowchart": {"subGraphTitleMargin": {"top": 0, "bottom": 8}}}}%%
flowchart LR
    subgraph clients["Clients"]
        mobile["Mobile app"]
        admin["Admin panel"]
    end

    subgraph entry["Entry point"]
        gateway["API gateway"]
    end

    subgraph services["Microservices"]
        subgraph spacing[" "]
            subgraph fixturesService["Fixtures"]
                fixtures["Fixtures API"]
                worker["Fixtures Worker"]
            end
            subgraph locationService["Location"]
                location["Location API"]
            end
            subgraph identityService["Identity"]
                identity["Identity API"]
            end
        end
    end

    subgraph infrastructure["Infrastructure"]
        db["PostgreSQL + PostGIS"]
        broker["RabbitMQ"]
        redis["Redis"]
    end

    subgraph providers["External providers"]
        sportsdb["TheSportsDB"]
        geo["Nominatim, Wikidata,<br/>Google Places"]
    end

    mobile --> gateway
    admin --> gateway
    gateway --> identity
    gateway --> fixtures
    gateway --> location
    services --> infrastructure
    worker --> sportsdb
    location --> geo

    %% An invisible frame: keeps the "Microservices" title away from the frames inside it.
    style spacing fill:none,stroke:none
```

The gateway is the only public entry point. Each microservice has its own databases on one PostgreSQL server, and
microservices exchange messages through RabbitMQ. The Fixtures microservice runs as two processes, the API and the
Worker. Redis is used only by Fixtures and Location.

## Subsystems

| Subsystem | Role | Technologies | Documentation |
|---|---|---|---|
| [backend](backend) | APIs, background work, gateway | .NET 10, Aspire, EF Core, Dapper, MassTransit, Quartz.NET, OpenIddict, YARP | [README](backend/README.md), [docs](backend/README.md#documentation) |
| [web-admin](web-admin) | Admin panel | React, TypeScript, Vite, MUI, TanStack Router, React Query | [README](web-admin/README.md) |
| [mobile](mobile) | App for users (Android, iOS) | React Native, Expo, React Native Paper, MapLibre | [README](mobile/README.md) |

## Prerequisites

- .NET 10 SDK
- Docker
- Node.js 22.18+, 24.3+ or 26+ with npm
- For the mobile app: the Android SDK with an emulator or a device (iOS needs macOS or EAS Build)
- A TheSportsDB key (the public test key is `123`) and a Google Places API key

## Quick start

Each step starts in the root directory of the repository.

**1. Backend.** Docker must be running.

```sh
cd backend
dotnet dev-certs https --trust
dotnet user-secrets set Parameters:postgres-password "<password>" --project src/Platform/Sporeo.AppHost
dotnet user-secrets set Parameters:identity-admin-password "<password>" --project src/Platform/Sporeo.AppHost
dotnet user-secrets set Parameters:thesportsdb-apikey "<key>" --project src/Platform/Sporeo.AppHost
dotnet user-secrets set Parameters:google-places-apikey "<key>" --project src/Platform/Sporeo.AppHost
dotnet run --project src/Platform/Sporeo.AppHost
```

The administrator password needs at least 8 characters with a digit, a lowercase and an uppercase letter. The backend
is ready when the Aspire dashboard shows the `gateway` resource as healthy.

**2. Admin panel**, in a new terminal:

```sh
cd web-admin
npm install
cp .env.example .env
npm run dev
```

Open http://localhost:5173 and sign in as `admin@sporeo.local` with the administrator password from step 1.

**3. Mobile app**, in a new terminal, with an Android emulator running:

```sh
cd mobile
npm install
cp .env.example .env   # set EXPO_PUBLIC_API_URL=http://10.0.2.2:5026
npm run android
```

For a physical device see [mobile/README.md](mobile/README.md#setup).

## Local addresses

| Address | What |
|---|---|
| http://localhost:5026 | API gateway |
| http://localhost:5026/scalar | API reference |
| http://localhost:5173 | Admin panel |
| https://localhost:17151 | Aspire dashboard, with the links to MailPit (local mailbox) and the other resources |

## API contracts

The services describe their APIs with OpenAPI, served by the gateway. The clients generate their hooks and types from
it with Orval: after an API change, run `npm run api:generate` in `web-admin` and `mobile` with the backend running.

## Tests

| Tests | Command | Documentation |
|---|---|---|
| Backend: unit, integration and background flows | `dotnet test Sporeo.slnx` in `backend` | [backend](backend/README.md#tests) |
| End-to-end: mobile app, Maestro | `npm run e2e` in `mobile` | [mobile/e2e](mobile/e2e/README.md) |
| End-to-end: admin panel, Playwright | `npm run e2e` in `web-admin` | [web-admin/e2e](web-admin/e2e/README.md) |
| End-to-end: background flows, xUnit | `dotnet test tests/E2E/Sporeo.E2E.Tests` in `backend` | [Sporeo.E2E.Tests](backend/tests/E2E/Sporeo.E2E.Tests/README.md) |

The end-to-end tests run against the whole system with the external providers replaced by
[stubs](backend/tests/E2E/Stubs/README.md). They run locally only; CI builds and tests the backend without them.
The Playwright and Maestro tests need the end-to-end environment started first (`npm run e2e:env`).

## License and authorship

Copyright (c) 2026 Maciej Rybka. The source code is released under the [MIT License](LICENSE). The hand-written source
files name the author and the license in their headers. After adding files, run `node tools/license-headers.mjs` to add
the missing headers; with `--check` it only lists the files without one.

### Third-party and generated code

The headers and the license do not cover:

- **Generated code:** the API clients generated by Orval (`generated` folders) and the EF Core migrations.
- **Quartz.NET:** the database schema script
  `backend/src/Modules/Fixtures/Sporeo.Fixtures.Migrator/Scripts/tables_postgres.sql`.
- **OpenStreetMap data:** the recorded Nominatim responses in `backend/tests/E2E/Stubs/__files/nominatim`,
  © OpenStreetMap contributors, available under the ODbL.
- **Libraries:** each keeps its own license. MediatR is available under RPL-1.5 or the license of Lucky Penny Software;
  this project uses the Community license, whose key is read from the `MEDIATR_LICENSE_KEY` environment variable
  (optional, never committed). FluentAssertions, used only by the tests, is free for non-commercial use.
