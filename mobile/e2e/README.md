# End-to-end tests of the mobile app

Maestro flows of the use cases of the mobile app, run on the Android emulator against the whole
system: gateway, microservices, broker, database and worker. Only the external providers are replaced, by the WireMock
stubs of `backend/tests/E2E/Stubs` (see its README for the data the flows rely on). The tests run locally only.

## Prerequisites

- An Android emulator running, its language English (en-US). The flows were written on the Medium Phone image
  (1080 × 2400, Android 16).
- [Maestro](https://github.com/mobile-dev-inc/maestro/releases) on the `PATH` (`maestro --version`); it needs Java 17
  or later.
- `adb` on the `PATH` (Android SDK platform-tools).

## Running

1. Start the end-to-end environment in its own terminal and wait for `Distributed application started`:

   ```
   npm run e2e:env
   ```

   It is the environment of the Playwright tests of web-admin (`Sporeo.E2E.AppHost`, gateway on port 5126).

2. Build and install the end-to-end variant of the app – once, and again after a change of the app:

   ```
   npm run e2e:build
   ```

   It is a release build of its own (`app.sporeo.e2e`, "Sporeo E2E", links `sporeo-e2e://`), next to the regular app on
   the emulator, with its API at `http://10.0.2.2:5126` (the host seen from the emulator) and plain HTTP allowed for
   that variant only. It regenerates `android/`, so before going back to the development build run
   `npm run e2e:restore`.

3. Run the flows:

   ```
   npm run e2e                                  # all flows
   npm run e2e -- e2e/flows/uc02-main.yaml      # one flow
   npm run e2e -- --include-tags=uc01           # the flows of a use case
   ```

## Why the end-to-end variant is a release build

The development build loads its JavaScript from Metro and opens the dev launcher first: the flows would depend on Metro
and `adb reverse`, which Maestro breaks by force-stopping the app at every launch, and on development overlays that
cover the screen. The release build carries its bundle, starts like the app of a user, and runs the code as shipped
(R8, Hermes).

## The position of the device

`e2e/run.ts` puts the device in central London (51.5072, -0.1276) for the whole run – the stub fixtures of the English
Premier League are around it – through mock location providers (gps, network, fused) it feeds through `adb` once a
second, and removes them at the end. `E2E_LOCATION="latitude,longitude"` sets another position.

The flows do not use the `setLocation` command of Maestro: on Android 16 its driver keeps resending the position and
crashes on the first one the system rejects ("location must not have realtime in the future"), which ends the flow.
The fused location of Google Play services, which the app reads, follows the mock providers only while they keep
reporting, hence the feed once a second rather than a single position.

## Layout

| Path                                        | What                                                                                               |
| ------------------------------------------- | -------------------------------------------------------------------------------------------------- |
| `flows/uc0N-*.yaml`                         | the flows, one file per scenario group of a use case, tagged by use case                           |
| `flows/common/launch.yaml`                  | the app from scratch (no session, history, filters or cache), location allowed, on the home screen |
| `flows/common/launch-without-location.yaml` | the app from scratch with the location permission denied                                           |
| `flows/common/open-filters.yaml`            | opens the filter panel unless it is open                                                           |
| `flows/common/dates.yaml`                   | dates relative to today, for the links and as the date fields show them                            |
| `flows/common/find-fixture.js`              | the id of a fixture by its name, through the admin API (runs on the host)                          |
| `run.ts`                                    | the runner: the position of the device, then `maestro test`                                        |
| `android.ts`                                | `e2e:build` and `e2e:restore`                                                                      |

## Rules

- **Provider data is only read.** The app reads the fixtures the end-to-end environment synchronized from the stubs;
  the flows change nothing on the server, so they can run any number of times on one environment, next to the
  Playwright tests.
- **Every flow starts from scratch** (`clearState`), so no flow depends on another one.
- **Selectors are the English texts** the user sees, as in the use cases. The app has no test ids.
- **Background work is awaited** with `extendedWaitUntil`, never with fixed sleeps.
- **The connection is cut with the airplane mode**, which every offline flow switches off again in `onFlowComplete`,
  even when it fails. The connection takes a few seconds to come back, so the launch subflow waits up to a minute for
  the home screen.

## What the flows cannot reach directly

- **The markers of the map** are native views of MapLibre, invisible to Maestro. Picking a fixture on the map
  taps the place of the marker on the screen: the camera centres on the device at a fixed zoom, so the
  place is fixed for a screen size. It was measured on the Medium Phone emulator; on another screen the assertions of
  the card that follows fail.
- **The date pickers and the radius slider** are native widgets. The flows open the search with the filters in its link
  (`sporeo-e2e://nearby/list?radiusKm=5&to=…`), as the app keeps them in the route, and check them in the filter panel.
- **A fixture without a venue** is on neither the map nor the list; the flow finds its id through the admin API and
  opens it by its link.
- **No maps app on the device** is not tested: the emulator has Google Maps and a flow cannot remove it.

## Changing the stubs

WireMock keeps the response templates it has read. After a change of a file in `backend/tests/E2E/Stubs/__files`,
restart the environment or reload the stubs (`curl -X POST http://localhost:5190/__admin/mappings/reset`). Fixtures
reach the database only with a sync: restarting the environment syncs the monitored leagues again.

## Coverage

| Use case                               | Flow                        | Scenarios                                                                      |
| -------------------------------------- | --------------------------- | ------------------------------------------------------------------------------ |
| Searching for fixtures nearby          | `uc01-main.yaml`            | map, a fixture picked on the map, its card, on to the details                  |
|                                        | `uc01-list.yaml`            | list of results sorted by distance                                             |
|                                        | `uc01-filters.yaml`         | sport and league filters, changing the sport, clearing the filters, no results |
|                                        | `uc01-dates-radius.yaml`    | date range and radius, reversed date range                                     |
|                                        | `uc01-permission.yaml`      | location permission refused, then granted                                      |
|                                        | `uc01-offline.yaml`         | no connection, then a retry                                                    |
| Searching for fixtures at any location | `uc02-main.yaml`            | searched place, recent locations, back to the device                           |
|                                        | `uc02-search-messages.yaml` | text too short, no matching places, provider limit                             |
|                                        | `uc02-offline.yaml`         | offline, only recent locations                                                 |
| Browsing the details of a fixture      | `uc03-main.yaml`            | details, venue, navigation to the maps app                                     |
|                                        | `uc03-not-found.yaml`       | fixture not found                                                              |
|                                        | `uc03-offline.yaml`         | no connection, then a retry                                                    |
|                                        | `uc03-no-venue.yaml`        | fixture without a venue                                                        |
