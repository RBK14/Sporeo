// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// Adds the license header to the hand-written source files of the repository, or replaces an older version of it.
//
//   node tools/license-headers.mjs           writes the headers
//   node tools/license-headers.mjs --check   only lists the files without the current header (exit code 1)
//
// Byte order marks, line endings and the first line of scripts and HTML documents are kept.
import { execFileSync } from 'node:child_process'
import fs from 'node:fs'
import path from 'node:path'

const HEADER = [
  'Sporeo - engineering thesis project',
  'Copyright (c) 2026 Maciej Rybka',
  'SPDX-License-Identifier: MIT',
]

// Generated or third-party code, and code outside the thesis. Migrations of the tests are hand-written, so only
// those under src are left out.
const EXCLUDED = [
  /^web-public\//,
  /\/generated\//,
  /^backend\/src\/.*\/Migrations\/[^/]+\.cs$/,
  /\/Scripts\/tables_postgres\.sql$/,
]

const lineComment = (prefix) => ({ open: `${prefix} `, close: '' })

const COMMENTS = {
  '.cs': lineComment('//'),
  '.ts': lineComment('//'),
  '.tsx': lineComment('//'),
  '.mts': lineComment('//'),
  '.js': lineComment('//'),
  '.mjs': lineComment('//'),
  '.yaml': lineComment('#'),
  '.yml': lineComment('#'),
  '.sql': lineComment('--'),
  '.html': { open: '<!-- ', close: ' -->' },
  Dockerfile: lineComment('#'),
}

const BOM = '﻿'
const FIRST_LINE = /^(#!.*|<!doctype html>)(\r?\n)/i

const commentOf = (file) => COMMENTS[path.basename(file)] ?? COMMENTS[path.extname(file)]

const escapeRegExp = (value) => value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')

const withHeader = (source, { open, close }) => {
  const bom = source.startsWith(BOM) ? BOM : ''
  let body = source.slice(bom.length)

  const first = FIRST_LINE.exec(body)?.[0] ?? ''
  body = body.slice(first.length)

  const eol = /\r\n/.test(source) ? '\r\n' : '\n'

  // The header of any earlier version: the same three lines whatever the project, the owner or the license.
  const line = (text) => `${escapeRegExp(open)}${text}[^\\r\\n]*\\r?\\n`
  const existing = new RegExp(
    `^${line('Sporeo - ')}${line('Copyright \\(c\\) ')}${line('SPDX-License-Identifier: ')}(?:\\r?\\n)?`,
  )
  body = body.replace(existing, '')

  const header = HEADER.map((text) => `${open}${text}${close}${eol}`).join('')

  return `${bom}${first}${header}${eol}${body}`
}

const root = execFileSync('git', ['rev-parse', '--show-toplevel'], { encoding: 'utf8' }).trim()
const files = execFileSync('git', ['ls-files', '-z', '--cached', '--others', '--exclude-standard'], {
  cwd: root,
  encoding: 'utf8',
  maxBuffer: 64 * 1024 * 1024,
})
  .split('\0')
  .filter((file) => file && commentOf(file) && !EXCLUDED.some((pattern) => pattern.test(file)))
  // Deleted, but not yet staged.
  .filter((file) => fs.existsSync(path.join(root, file)))

const check = process.argv.includes('--check')
const outdated = []

for (const file of files) {
  const fullPath = path.join(root, file)
  const source = fs.readFileSync(fullPath, 'utf8')
  const result = withHeader(source, commentOf(file))

  if (result !== source) {
    outdated.push(file)

    if (!check) {
      fs.writeFileSync(fullPath, result)
    }
  }
}

if (check) {
  outdated.forEach((file) => console.log(file))
}

console.log(`${files.length} files, ${outdated.length} ${check ? 'without the current header' : 'updated'}.`)

if (check && outdated.length > 0) {
  process.exit(1)
}
