// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// Finds the id of a fixture by its name through the admin API of the end-to-end environment, for the flows that open
// a fixture by its link. Runs on the host, where the gateway is http://localhost:5126.
// Input: FIXTURE_NAME. Output: output.fixtureId.
const gateway = 'http://localhost:5126'

const token = json(
  http.post(`${gateway}/connect/token`, {
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body:
      'grant_type=password&client_id=sporeo-web&username=admin%40sporeo.local' +
      '&password=' +
      encodeURIComponent('e2e-Admin-P@ssw0rd'),
  }).body,
).access_token

const page = json(
  http.get(`${gateway}/api/v1/admin/fixtures?SearchTerm=${encodeURIComponent(FIXTURE_NAME)}&PageSize=10`, {
    headers: { Authorization: `Bearer ${token}` },
  }).body,
)

const fixture = page.items.find((item) => item.name === FIXTURE_NAME)
if (!fixture) throw new Error(`No fixture named ${FIXTURE_NAME}`)
output.fixtureId = fixture.id
