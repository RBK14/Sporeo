// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

/**
 * Generates and builds the Android app for the end-to-end tests, and back.
 *
 *   node e2e/android.ts build     the end-to-end variant (app.sporeo.e2e), a release build installed on the running
 *                                 emulator, its API the gateway of the end-to-end environment
 *   node e2e/android.ts restore   android/ regenerated for the regular development build again
 *
 * Both regenerate android/ (expo prebuild --clean), which deletes android/local.properties; the script writes it again
 * with the SDK and the newest CMake of the SDK, which the Windows build needs (older CMake fails on long paths).
 */
import { spawnSync } from 'node:child_process'
import fs from 'node:fs'
import path from 'node:path'

// The gateway of the end-to-end environment (Sporeo.E2E.AppHost), seen from the emulator: the host is 10.0.2.2.
const DEFAULT_E2E_API_URL = 'http://10.0.2.2:5126'

const mode = process.argv[2]
if (mode !== 'build' && mode !== 'restore') {
  console.error('Usage: node e2e/android.ts build|restore')
  process.exit(1)
}

const run = (command: string, args: string[], env: NodeJS.ProcessEnv) => {
  console.log(`> ${command} ${args.join(' ')}`)
  // A shell so that npx resolves on Windows too.
  const result = spawnSync(command, args, { stdio: 'inherit', env, shell: true })
  if (result.status !== 0) process.exit(result.status ?? 1)
}

const escapeProperty = (value: string) => value.replaceAll('\\', '\\\\').replaceAll(':', '\\:')

const writeLocalProperties = () => {
  const sdk = process.env.ANDROID_HOME ?? process.env.ANDROID_SDK_ROOT
  if (!sdk) {
    console.warn('ANDROID_HOME is not set: android/local.properties is not written.')
    return
  }

  const lines = [`sdk.dir=${escapeProperty(sdk)}`]
  const cmakeRoot = path.join(sdk, 'cmake')
  if (fs.existsSync(cmakeRoot)) {
    const newest = fs
      .readdirSync(cmakeRoot)
      .sort((a, b) => a.localeCompare(b, undefined, { numeric: true }))
      .at(-1)
    if (newest) lines.push(`cmake.dir=${escapeProperty(path.join(cmakeRoot, newest))}`)
  }

  fs.writeFileSync(path.join('android', 'local.properties'), `${lines.join('\n')}\n`)
  console.log(`android/local.properties: ${lines.join(', ')}`)
}

if (mode === 'build') {
  // EXPO_PUBLIC_ values are inlined into the bundle when it is built; an existing process value wins over .env.
  const env: NodeJS.ProcessEnv = {
    ...process.env,
    APP_VARIANT: 'e2e',
    EXPO_PUBLIC_API_URL: process.env.E2E_API_URL ?? DEFAULT_E2E_API_URL,
  }

  run('npx', ['expo', 'prebuild', '--platform', 'android', '--clean', '--no-install'], env)
  writeLocalProperties()
  // Release: the bundle is inside the APK, so the tests need no Metro and see no development overlays.
  run('npx', ['expo', 'run:android', '--variant', 'release', '--no-bundler'], env)
} else {
  const env: NodeJS.ProcessEnv = { ...process.env }
  delete env.APP_VARIANT

  run('npx', ['expo', 'prebuild', '--platform', 'android', '--clean', '--no-install'], env)
  writeLocalProperties()
}
