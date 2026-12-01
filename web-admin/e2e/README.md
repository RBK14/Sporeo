# End-to-end tests of the admin panel

Playwright tests of the use cases of the admin panel, run against the whole
system: gateway, microservices, broker, database and worker. Functions of the panel outside
these use cases are not covered. Only the external providers are replaced, by the WireMock
stubs of `backend/tests/E2E/Stubs` (see its README for the data the tests rely on). The tests run locally only.

## Running

1. Start the end-to-end environment in its own terminal and wait for `Distributed application started`:

   ```
   npm run e2e:env
   ```

   It starts with empty databases every time. Stop it with Ctrl+C, so Aspire removes its containers.

2. Run the tests (the Vite dev server in the `e2e` mode, on port 5183, is started when it is not running yet):

   ```
   npm run e2e            # all tests
   npm run e2e:ui         # Playwright UI mode, for writing and debugging tests
   npm run e2e:report     # the HTML report of the last run
   ```

The development environment (`Sporeo.AppHost`, Vite on 5173) may run at the same time: the end-to-end environment has
its own ports (gateway 5126, web 5183, stubs 5190, MailPit 5191).

## Layout

| Path | What |
|---|---|
| `specs/` | one spec per use case |
| `pages/` | page objects: `ListPage` (leagues, fixtures, venues), `CatalogPage`, sign-in pages; `ui.ts` – dialogs, fields, selects, messages |
| `support/test.ts` | the `test` to import: adds the `adminPage` fixture (a fresh administrator session) |
| `support/session.ts` | sign-in through the token endpoint and the session put into the browser |
| `support/accounts.ts` | accounts without the Admin role, registered and confirmed through MailPit |
| `support/mailpit.ts` | the links of the e-mails Identity sends |
| `support/adminApi.ts` | the admin API (typed by the Orval models): arranges a test's own data, checks effects the panel does not show |

## Rules

- **Own data.** A test creates what it changes, under a unique name (`support/names.ts`), and never assumes the exact
  content of a list: the database is shared by every test of a run.
- **A session per test.** Every refresh rotates the refresh token and a reused one ends the whole session, so tests do
  not share a saved `storageState`; `adminPage` signs in through the API instead. Only the sign-in spec uses the sign-in form.
- **Selectors by role and name**, with the English texts (the panel starts in English). The fields are found with
  `getByRole('textbox', { name, exact: true })`: their labels also hold the required mark.
- **Background work** (sync, geocoding, e-mails) is awaited with `expect.poll` or `toPass`, never with fixed sleeps.
- **Provider data is only read.** The fixtures and venues of the stubs are shared by every test: the tests open their
  dialogs and cancel, or undo what they change (e.g. a league or venue locked and then returned to the sync). Every
  other change is made on the test's own records, so the whole suite can be run again on the same environment.
- **`[simulated]` scenarios** answer one request of the panel with an API error (`failWith` in `pages/ui.ts`): a
  provider outage, a concurrent change or a record locked by the sync cannot be caused on demand. They check how the
  panel reacts; what the API does in these cases is covered by the integration tests of the backend.

## Coverage

| Use case | Spec | Scenarios |
|---|---|---|
| Sign-in | `uc04-sign-in.spec.ts` | signing in, return to the page that redirected to the sign-in, invalid fields, password reset, wrong credentials and lockout, account without the administrator role |
| Monitored leagues | `uc05-monitored-leagues.spec.ts` | monitoring a league, unavailable catalog (simulated), catalog refresh, catalog changed meanwhile (simulated), local league, edit that locks a league from the sync, return to the sync, deletion, league being synchronized (simulated) |
| Fixtures | `uc06-fixtures.spec.ts` | list, filters and details, filters narrowed by sport and league, no results, local fixture, edit that locks a fixture from the sync, allowed statuses, finished fixture, deletion (with the public nearby search), fixture being synchronized (simulated) |
| Venues | `uc07-venues.spec.ts` | setting the location, geocoding of a new venue (through the stubs), geocoding again, return to the sync, deletion, invalid coordinates and address, venue being synchronized (simulated) |
