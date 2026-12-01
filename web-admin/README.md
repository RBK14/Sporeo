# Sporeo admin panel

The administration panel of [Sporeo](../README.md): the provider catalog and monitored leagues, sports, fixtures and
venues. It also serves the pages the account e-mails link to (`/reset-password` and `/confirm-email`).

Built with Vite, React, TypeScript, MUI, TanStack Router, React Query, Zustand, React Hook Form with Zod, and i18next
(English and Polish).

## Prerequisites

- Node.js 22.18+, 24.3+ or 26+ with npm
- The backend running locally (see [backend/README.md](../backend/README.md#running-locally))

## Setup

Commands run from `web-admin`:

```sh
npm install
cp .env.example .env
npm run dev            # http://localhost:5173
```

Sign in as `admin@sporeo.local` with the `identity-admin-password` set in the AppHost secrets. Only accounts with the
`Admin` role can use the panel.

## Environment variables

The defaults in [.env.example](.env.example) match the local backend.

| Variable | Used by |
|---|---|
| `VITE_API_URL` | The app: base URL of the gateway. Required, the dev server and the build fail without it |
| `FIXTURES_API_OPENAPI_URL`, `IDENTITY_API_OPENAPI_URL`, `GATEWAY_OPENAPI_URL` | Orval (`npm run api:generate`), the documents served by the gateway; not part of the bundle |

Keep port 5173: the AppHost allows only that origin in CORS and points the e-mail links at it.

## Scripts

| Script | What it does |
|---|---|
| `npm run dev` | Starts the dev server |
| `npm run build` | Type-checks and builds the static files into `dist/` |
| `npm run preview` | Serves the built `dist/` |
| `npm run typecheck` | Type-checks without building |
| `npm run lint` / `npm run lint:fix` | Runs ESLint / fixes what it can |
| `npm run api:generate` | Generates the API client from OpenAPI, see below |
| `npm run e2e:env` | Starts the end-to-end environment |
| `npm run e2e` / `npm run e2e:ui` / `npm run e2e:report` | Runs the Playwright tests / opens the UI mode / shows the last report |

## Structure

```
src/
  app/        router and query client
  assets/     brand images
  features/   auth, catalogs, dashboard, fixtures, leagues, providers, seasons, sports, venues
  shared/     api, components, hooks, i18n, layout, model, notifications, styles, themes, utils
orval/        steps of the API generation
e2e/          Playwright tests
```

Seasons have no page of their own: they are managed on the details page of their league.

## API client

The OpenAPI documents of the backend are the source of truth for the data types. With the backend running,
`npm run api:generate` writes the React Query hooks and models of each feature to `src/features/*/api/generated`
(for Fixtures, the admin endpoints only) and moves the models shared by several features to
`src/shared/api/generated`. Do not edit the generated files; run the script again after the API changes.

`/connect/token` is not described by OpenAPI, so its client is written by hand
(`src/features/auth/api/oauthClient.ts`).

## Tests

The use cases of the panel are covered by Playwright tests run against the whole system, see
[e2e/README.md](e2e/README.md).
