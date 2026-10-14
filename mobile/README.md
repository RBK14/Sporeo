# Sporeo mobile

The Sporeo app for iOS and Android, built with Expo (SDK 57), Expo Router and React Native Paper. It uses the public Fixtures API. The web app uses the `/admin/` endpoints.

## Setup

```sh
npm install
cp .env.example .env   # fill in the values
npm run android        # builds and installs the dev client (expo run:android)
npm start              # Metro for an installed dev client
```

The app runs as a **development build** (`expo-dev-client`), not in Expo Go. `ios/` and `android/` are generated from `app.config.ts` (Continuous Native Generation). They are gitignored, so don't edit them by hand. Builds for iOS run on macOS or EAS Build.

| Variable                       | Used by                                                                                                   |
| ------------------------------ | --------------------------------------------------------------------------------------------------------- |
| `EXPO_PUBLIC_FIXTURES_API_URL` | axios base URL. The Android emulator reaches the host at `10.0.2.2`; a device needs the machine's LAN IP. |
| `FIXTURES_API_OPENAPI_URL`     | Orval (`npm run api:generate`)                                                                            |

## Scripts

| Script                      |                                                                                                                                                                         |
| --------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `npm run api:generate`      | Generates React Query hooks and models from OpenAPI into `src/features/*/api/generated` (public endpoints only), then moves shared models to `src/shared/api/generated` |
| `npm run typecheck`         | App (`tsconfig.json`) and Orval tooling (`tsconfig.node.json`)                                                                                                          |
| `npm run lint` / `lint:fix` | ESLint (Expo + typescript-eslint type-checked + react-hooks + react-native)                                                                                             |
| `npm run format`            | Prettier                                                                                                                                                                |
| `npm run prebuild`          | Regenerates `ios/` and `android/`                                                                                                                                       |

## Structure

```
src/
  app/          Expo Router routes only – thin files that render feature screens (index = Events)
  features/     fixtures, auth, leagues, sports, venues – api/generated, components, model, screens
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
- Sign-in is not wired yet. The axios instance already sends the token from `authStore` (stored in SecureStore) and clears it on 401.
