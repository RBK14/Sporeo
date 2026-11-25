# End-to-end tests of the background flows

xUnit tests of the use cases the server runs on its own: the short-term and long-term synchronization of fixtures
(UC-08, UC-09), the geocoding of venues (UC-10) and the refresh of the provider catalog (UC-11), plus one test of the
whole path of a fixture from the provider to the search of the mobile app. They run against the whole system: gateway,
microservices, worker, broker, database and cache. Only the external providers are replaced, by the WireMock stubs of
`../Stubs`. The tests run locally only.

## Running

Docker must be running. From `backend`:

```
dotnet test tests/E2E/Sporeo.E2E.Tests
```

Each run starts its own environment with Aspire.Hosting.Testing (`Sporeo.E2E.AppHost`, about half a minute) and removes
it at the end; the whole run takes about two minutes. It uses free ports, so it may run next to the development
environment and next to the environment of the Playwright tests (`npm run e2e:env` in `web-admin`).

On CI (`CI=true`) the project is built with the solution but is not a test project, so `dotnet test Sporeo.slnx` skips
it.

## How the environment differs

The tests start `Sporeo.E2E.AppHost` with two switches the Playwright environment leaves off:

- `E2E:FixedPorts=false`: Aspire picks free ports.
- `E2E:ManualSchedules=true`: the cron triggers of the worker never fire, and the worker polls its job store every
  second (`Worker:SchedulerIdleWaitTime`). The tests decide when a sync or a catalog refresh runs.

Both environments retry failed messages within seconds instead of minutes, so a message that keeps failing is
dead-lettered while a test waits.

## Layout

| Path | What |
|---|---|
| `UseCases/` | one class per use case (`Uc08ShortTermSyncTests`, …) and `FullFlowTests` |
| `Infrastructure/E2EEnvironment.cs` | starts and stops the environment, once for the whole run |
| `Infrastructure/E2ETest.cs`, `SyncTest.cs` | the bases of the tests: a clean request journal, the added stub mappings removed, the leagues of a sync test |
| `Infrastructure/Eventually.cs`, `Consistently.cs` | waiting for an outcome, and checking that one stays unchanged |
| `Clients/AdminApi.cs` | the admin API through the gateway, signed in as the seeded administrator; typed by `Sporeo.Fixtures.Contracts` |
| `Clients/WorkerJobs.cs` | fires the jobs of the worker in place of their cron triggers |
| `Clients/WorkerLogs.cs` | the console log of the worker, for outcomes the API does not show |
| `Clients/ProviderStubs.cs` | mappings of the test and the request journal of the stubs |
| `Clients/ProviderLeague.cs`, `GeocodingStubs.cs` | what TheSportsDB answers for one league, and what the geocoding providers answer for one venue |

## Rules

- **One test at a time.** The tests share one environment and count the requests in the journal of the stubs, so they
  run in one collection without parallelization. The journal is emptied before each test.
- **Own data.** A test adds venues under a unique name and takes leagues of its own ("E2E League 01" – "30" of the
  stubs); it answers their requests with mappings of its own (priority 1, above the recorded ones), which are removed
  after it. A sync test stops monitoring its leagues at the end, so later runs of the sync leave them out.
- **Jobs fired on demand.** `WorkerJobs` adds a one-off Quartz trigger to the job store of the worker (a scheduler of
  its own, without threads, never started); the worker runs the job as if its cron trigger had fired.
- **Outcomes through the API and the stubs only**, never the database: the state through the admin API, the traffic
  to the providers through the request journal (e.g. no request for a venue that has coordinates, one request for two
  venues at the same address).
- **"Nothing changed" only after the work is done.** A check that a record was left as it was first waits for the
  line the worker logs at the end of the step (e.g. `Fixture batch sync of league {id}`, `Catalog refresh (Manual)
  skipped.`); otherwise it would also pass when the work never ran. Where no such line exists (manual coordinates
  winning over a late geocoding result), `Consistently` checks the value for a period longer than the work takes.
- **No fixed sleeps**: background work is awaited with `Eventually`.
- **Rate limits with `Retry-After: 1`.** A 429 of TheSportsDB starts a cooldown shared by every request of the worker;
  one second keeps it from holding back the next tests. Geocoding failures of the fallback use a 429 of Wikidata (the
  client retries it after `Retry-After`, one second here).

## Left to other levels

- UC-08 6a (a league locked by an operation of the administrator) and 6b (a league deleted during the sync) are races
  that cannot be caused on demand: the integration tests of the Fixtures module cover them.
- The statistics of a sync (UC-08 step 8, UC-09 step 5) are metrics of the worker, not data the API shows.
