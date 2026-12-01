// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ConfigContext, type ExpoConfig } from 'expo/config'

// The end-to-end variant (APP_VARIANT=e2e, built by `npm run e2e:build`): a release build for the Maestro tests that
// talks to the end-to-end environment over plain HTTP. Its own package, name and scheme let it sit next to the regular
// app on one device without the two answering the same links.
const IS_E2E = process.env.APP_VARIANT === 'e2e'

const BUNDLE_ID = IS_E2E ? 'app.sporeo.e2e' : 'app.sporeo'

export default ({ config }: ConfigContext): ExpoConfig => ({
  ...config,
  name: IS_E2E ? 'Sporeo E2E' : 'Sporeo',
  slug: 'sporeo',
  scheme: IS_E2E ? 'sporeo-e2e' : 'sporeo',
  version: '1.0.0',
  orientation: 'portrait',
  // Light and dark themes follow the device setting.
  userInterfaceStyle: 'automatic',
  icon: './assets/images/icon.png',
  ios: {
    bundleIdentifier: BUNDLE_ID,
    supportsTablet: true,
    icon: {
      light: './assets/images/icon.png',
      dark: './assets/images/icon-dark.png',
      tinted: './assets/images/icon-tinted.png',
    },
  },
  android: {
    package: BUNDLE_ID,
    versionCode: 1,
    adaptiveIcon: {
      foregroundImage: './assets/images/android-icon-foreground.png',
      backgroundImage: './assets/images/android-icon-background.png',
      monochromeImage: './assets/images/android-icon-monochrome.png',
      backgroundColor: '#2584FF',
    },
    predictiveBackGestureEnabled: false,
  },
  plugins: [
    [
      'expo-build-properties',
      {
        // Pinned explicitly so an SDK upgrade cannot move them silently.
        android: {
          minSdkVersion: 24,
          // SDK 58 modules require compiling against 37; the target stays at 36.
          compileSdkVersion: 37,
          targetSdkVersion: 36,
          // Only the end-to-end variant: its gateway is the local one on plain HTTP (http://10.0.2.2:5126).
          ...(IS_E2E && { usesCleartextTraffic: true }),
        },
      },
    ],
    'expo-router',
    'expo-localization',
    'expo-secure-store',
    [
      'expo-location',
      {
        // Foreground only – events are searched around the user's position.
        locationWhenInUsePermission: 'Sporeo uses your location to show sports events near you.',
      },
    ],
    // OpenFreeMap vector map with native clustering – no API key needed.
    '@maplibre/maplibre-react-native',
    '@react-native-community/datetimepicker',
    [
      'expo-splash-screen',
      {
        image: './assets/images/splash-icon.png',
        // The images keep the logo inside the central 2/3 circle that Android 12+ masks the splash icon to.
        imageWidth: 240,
        resizeMode: 'contain',
        // A single colour only – Brand Primary approximates the brand gradient.
        backgroundColor: '#2584FF',
        dark: {
          image: './assets/images/splash-icon-dark.png',
          backgroundColor: '#000000',
        },
      },
    ],
  ],
  experiments: {
    typedRoutes: true,
  },
})
