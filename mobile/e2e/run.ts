// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

/**
 * Runs the Maestro flows (e2e/flows) with the device at a fixed GPS position.
 *
 *   node e2e/run.ts [flow or folder, e2e/flows by default] [maestro test options, e.g. --include-tags=uc01]
 *
 * The position comes from mock location providers fed through adb once a second for the whole run, not from the
 * setLocation command of Maestro: on Android 16 its driver keeps resending the position and crashes on the first one
 * the system rejects ("location must not have realtime in the future"), which ends the flow. The fused location of
 * Google Play services, which the app reads, follows the mock providers only while they keep reporting.
 *
 * The position is London (the fixtures of the English Premier League in the stubs are around it), or E2E_LOCATION as
 * "latitude,longitude". The mock providers are removed at the end, so the emulator gets its own position back.
 */
import { execFile, spawn } from 'node:child_process'

const LONDON = '51.5072,-0.1276'
const PROVIDERS = ['gps', 'network', 'fused']

const location = process.env.E2E_LOCATION ?? LONDON

const adb = (...args: string[]) =>
  new Promise<void>((resolve) => {
    // Failures are ignored: a provider may already exist, or not exist yet when it is removed.
    execFile('adb', ['shell', ...args], () => resolve())
  })

const setUp = async () => {
  // The shell user may feed mock locations only with this app op.
  await adb('appops', 'set', 'com.android.shell', 'android:mock_location', 'allow')
  for (const provider of PROVIDERS) {
    await adb('cmd', 'location', 'providers', 'add-test-provider', provider)
    await adb('cmd', 'location', 'providers', 'set-test-provider-enabled', provider, 'true')
  }
}

const report = () =>
  Promise.all(
    PROVIDERS.map((provider) =>
      adb(
        'cmd',
        'location',
        'providers',
        'set-test-provider-location',
        provider,
        '--location',
        location,
        '--accuracy',
        '5',
      ),
    ),
  )

const tearDown = async () => {
  for (const provider of PROVIDERS) {
    await adb('cmd', 'location', 'providers', 'remove-test-provider', provider)
  }
}

await setUp()
await report()

let reporting = false
const timer = setInterval(() => {
  if (reporting) return
  reporting = true
  void report().finally(() => (reporting = false))
}, 1000)

console.log(`Device position: ${location}`)

// A shell so that maestro.bat resolves on Windows too.
const args = process.argv.slice(2)
const target = args[0] && !args[0].startsWith('-') ? [] : ['e2e/flows']
const maestro = spawn('maestro', ['test', ...target, ...args], { stdio: 'inherit', shell: true })

const finish = async (code: number) => {
  clearInterval(timer)
  await tearDown()
  process.exit(code)
}

process.on('SIGINT', () => maestro.kill('SIGINT'))
maestro.on('exit', (code) => void finish(code ?? 1))
