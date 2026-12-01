# Sporeo mobile

The app of [Sporeo](../README.md) for iOS and Android: fixtures nearby or at any location, on a map and as a list, with their details, venues and navigation, and the user's account. Built with Expo (SDK 58), Expo Router and React Native Paper; the map is MapLibre with OpenFreeMap, which needs no API key. It uses the public endpoints of Fixtures and the Location and Identity APIs, all through the gateway.

## Prerequisites

- Node.js 22.18+, 24.3+ or 26+ with npm
- Android: the Android SDK with an emulator or a device, and a JDK for Gradle
- iOS: macOS with Xcode, or EAS Build
- The backend running locally (see [backend/README.md](../backend/README.md#running-locally))

## Setup

Commands run from `mobile`:

```sh
npm install
cp .env.example .env   # fill in the values
npm run android        # builds and installs the dev client (expo run:android)
npm start              # Metro for an installed dev client
```

The app runs as a **development build** (`expo-dev-client`), not in Expo Go. `ios/` and `android/` are generated from `app.config.ts` (Continuous Native Generation). They are gitignored, so don't edit them by hand. Builds for iOS run on macOS or EAS Build.

| Variable                                                                                                  | Used by                                                                                                                                         |
| --------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------- |
| `EXPO_PUBLIC_API_URL`                                                                                     | axios base URL: the gateway, which every API sits behind. The Android emulator reaches the host at `10.0.2.2`; for a physical device see below. |
| `FIXTURES_API_OPENAPI_URL`, `LOCATION_API_OPENAPI_URL`, `IDENTITY_API_OPENAPI_URL`, `GATEWAY_OPENAPI_URL` | Orval (`npm run api:generate`), the documents served by the gateway                                                                             |

On the emulator, plain HTTP to the local gateway works because the debug build allows cleartext traffic; release builds don't, so they need HTTPS.

The local gateway listens only on loopback. A physical device reaches it in one of two ways:

- **Android over USB:** `adb reverse tcp:5026 tcp:5026` and `EXPO_PUBLIC_API_URL=http://localhost:5026`. Like the Metro reverse, it drops after the app is force-stopped.
- **Any device, iPhone included:** a tunnel to port 5026 (ngrok, cloudflared, Dev Tunnels) and its `https://…` address in `EXPO_PUBLIC_API_URL`. `expo start --tunnel` tunnels only Metro, not the API.

## Scripts

| Script                            | What it does                                                                                                                                                            |
| --------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `npm start` / `start:clean`       | Metro for the dev client / with a cleared cache                                                                                                                         |
| `npm run android` / `ios`         | Builds and installs the dev client                                                                                                                                      |
| `npm run prebuild`                | Regenerates `ios/` and `android/`                                                                                                                                       |
| `npm run api:generate`            | Generates React Query hooks and models from OpenAPI into `src/features/*/api/generated` (public endpoints only), then moves shared models to `src/shared/api/generated` |
| `npm run typecheck`               | App (`tsconfig.json`) and Node tooling (`tsconfig.node.json`)                                                                                                           |
| `npm run lint` / `lint:fix`       | ESLint (Expo + typescript-eslint type-checked + react-hooks + react-native)                                                                                             |
| `npm run format` / `format:check` | Prettier: writes / only checks                                                                                                                                          |
| `npm run e2e:env`                 | Starts the end-to-end environment                                                                                                                                       |
| `npm run e2e:build`               | Builds and installs the end-to-end variant (`app.sporeo.e2e`, release, API `http://10.0.2.2:5126`) on the running emulator; regenerates `android/` for it               |
| `npm run e2e`                     | Runs the Maestro flows of the end-to-end tests on the emulator                                                                                                          |
| `npm run e2e:restore`             | Regenerates `android/` for the regular development build after `e2e:build`                                                                                              |

## Structure

```
src/
  app/          Expo Router routes only – thin files that render feature screens (index = Home)
  features/     account, auth, fixtures, home, leagues, locations, sports, venues – api/generated, components, model, screens
  shared/       api (axios + Orval mutator, query client), components, feedback, hooks, i18n, map, providers, theme, types, utils
assets/images/  generated icons, splash and backgrounds
assets-src/     original brand artwork the images above are produced from
```

## Tests

The use cases of the app are covered by Maestro flows run on the Android emulator against the whole system, see [e2e/README.md](e2e/README.md).

## Brand assets

The files in `assets/images/` are produced from `assets-src/brand/`:

- **iOS icon:** light, dark and tinted variants, 1024² with no alpha channel.
- **Android adaptive icon:** the white mark at 40% of the canvas, so it stays inside the circular mask, over the blue background, plus a monochrome layer.
- **Splash:** the white mark on `#2584FF`, and the colour mark on black in dark mode.

The marks are about 500px wide. Before release, replace them with SVG or larger sources.

## Known gaps

- Favorites and notifications only announce the feature; Favorites ask a guest to sign in.
- Fixtures and venues show placeholder images, because the API does not provide any yet.
- The reset and confirmation links in the e-mails open the web app ([web-admin](../web-admin/README.md)).
