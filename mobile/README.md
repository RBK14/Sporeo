# Sporeo mobile

The Sporeo app for iOS and Android, built with Expo (SDK 58), Expo Router and React Native Paper. It uses the public Fixtures API. The web app uses the `/admin/` endpoints.

## Setup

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

| Script                      |                                                                                                                                                                         |
| --------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `npm run api:generate`      | Generates React Query hooks and models from OpenAPI into `src/features/*/api/generated` (public endpoints only), then moves shared models to `src/shared/api/generated` |
| `npm run typecheck`         | App (`tsconfig.json`) and Orval tooling (`tsconfig.node.json`)                                                                                                          |
| `npm run lint` / `lint:fix` | ESLint (Expo + typescript-eslint type-checked + react-hooks + react-native)                                                                                             |
| `npm run format`            | Prettier                                                                                                                                                                |
| `npm run prebuild`          | Regenerates `ios/` and `android/`                                                                                                                                       |
| `npm run e2e`               | Runs the Maestro flows of the end-to-end tests on the emulator – see [e2e/README.md](e2e/README.md)                                                                     |
| `npm run e2e:build`         | Builds and installs the end-to-end variant (`app.sporeo.e2e`, release, API `http://10.0.2.2:5126`) on the running emulator; regenerates `android/` for it               |
| `npm run e2e:restore`       | Regenerates `android/` for the regular development build after `e2e:build`                                                                                              |

## Structure

```
src/
  app/          Expo Router routes only – thin files that render feature screens (index = Events)
  features/     account, fixtures, auth, leagues, sports, venues – api/generated, components, model, screens
  shared/       api (axios + Orval mutator, query client), components, hooks, i18n, theme, providers, utils
assets/images/  generated icons, splash and backgrounds
assets-src/     original brand artwork the images above are produced from
```

## Brand assets

The files in `assets/images/` are produced from `assets-src/brand/`:

- **iOS icon:** light, dark and tinted variants, 1024² with no alpha channel.
- **Android adaptive icon:** the white mark at 40% of the canvas, so it stays inside the circular mask, over the blue background, plus a monochrome layer.
- **Splash:** the white mark on `#2584FF`, and the colour mark on black in dark mode.

The marks are about 500px wide. Before release, replace them with SVG or larger sources.

## Known gaps

- The app has a single screen for now: the Events list. The map was removed; it can come back once `GET /api/v1/fixtures/nearby` returns coordinates.
- Sign-in, sign-up and the password reset request work (`src/app/(auth)`, session in `src/features/auth/session`). The profile (`src/features/account`) changes the display name, signs out on this device or everywhere and deletes the account; Favorites ask a guest to sign in. The reset and confirmation links in the e-mails open the web app.
