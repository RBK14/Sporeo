# Provider stubs of the end-to-end environment

`Sporeo.E2E.AppHost` runs WireMock (`wiremock/wiremock:3.13.2-alpine`) on `http://localhost:5190` with this folder
mounted as `/home/wiremock`. `fixtures-worker` and `location-api` call it instead of the external providers:

| Prefix | Replaces | Called by |
|---|---|---|
| `/thesportsdb/api/v1/json/{key}/` | TheSportsDB v1 | fixtures-worker (catalog, sync) |
| `/nominatim/` | Nominatim | location-api (geocoding, health check) |
| `/wikidata/w/` | Wikidata (geocoding fallback) | location-api |
| `/google/places/v1/` | Google Places (New): autocomplete and place details | location-api (location search of the mobile app) |

## Where the responses come from

The bodies were recorded from the real services on 2026-11-23 and then cut down:

- `thesportsdb/all_sports.json`, `all_leagues.json` – recorded with the public test key; the Polish Ekstraklasa (4422)
  is added in the same shape, because the free key does not list it.
- `thesportsdb/{league}_{past|next|season}.json` – the recorded event shape (`eventspastleague.php?id=4422`), with
  the fixtures of the scenarios. Dates are WireMock templates relative to the moment of the request
  (`{{now offset='3 days' format='yyyy-MM-dd'}}`), so the fixtures stay "upcoming" and "finished".
- `nominatim/*.json` – recorded answers for the exact queries location-api sends (`name, [street,] [city,] country`,
  lower case).
- `wikidata/search_empty.json` – written by hand in the documented shape of an empty `list=search` answer of the MediaWiki
  API (the answer the fallback gets for any venue a test has not stubbed).
- `google-places/*.json` – written by hand in the documented shape of Places API (New) `places:autocomplete` and
  `places/{id}` (no key to record), with the fields location-api asks for.

Any address without its own mapping gets an empty Nominatim answer and an empty search result from Wikidata, so the venue is
marked as not found. Any league other than 4422 and 4328 has no events.

## Data the tests rely on

The Fixtures seed monitors the English Premier League, German Bundesliga and Italian Serie A, so they are synced as
soon as the environment starts (short-term sync: the past and next fixtures).

| League (provider id) | Role |
|---|---|
| English Premier League (4328) | monitored from the start; the provider fixtures and venues of the panel scenarios |
| Polish Ekstraklasa (4422) | not monitored at start; the league the monitoring scenario (UC-05) switches on |
| E2E League 01 – 30 (990101 – 990130) | for the xUnit tests of the sync (`Sporeo.E2E.Tests`): each test takes one, answers its requests with mappings of its own and stops monitoring it afterwards |
| other leagues | listed in the catalog, no fixtures |

English Premier League, season `2026-2027`:

| Fixture | Start | Status | Venue | Geocoding |
|---|---|---|---|---|
| Arsenal vs Liverpool | -6 days | FT | Emirates Stadium | found |
| Manchester United vs Chelsea | -1 day | FT | Old Trafford | found |
| Arsenal vs Chelsea | +2 days | NS | Emirates Stadium | found |
| Liverpool vs Manchester United | +3 days | NS | Anfield | found |
| Brentford vs Fulham | +5 days | NS | E2E Unmapped Stadium | not found |
| Tottenham Hotspur vs Arsenal | +6 days | NS | – | – |
| Chelsea vs Tottenham Hotspur | +9 days | NS | Stamford Bridge | found |
| Chelsea vs Liverpool (long-term sync only) | +20 days | NS | Stamford Bridge | found |

Polish Ekstraklasa, season `2026-2027`: Wisła Płock vs Legia Warsaw (-1 day, FT, Orlen Stadion), Wieczysta Kraków vs
Motor Lublin (+1 day, NS, Stadion Miejski im Henryka Reymana), Legia Warsaw vs Lech Poznań (+3 days, NS, Stadion
Wojska Polskiego); all venues are found.

Location search of the mobile app (Google Places), matched by the start of the typed text, whatever its case:

| Typed text | Suggestions | Coordinates |
|---|---|---|
| `lon…` | London, UK; London, ON, Canada | 51.5072, -0.1276; 42.9849, -81.2453 (no fixtures around) |
| `manch…` | Manchester, UK | 53.4808, -2.2426 |
| `ratelimited…` | – (HTTP 429, the provider limit) | – |
| anything else | none | – |

A venue created by a test with a name starting with `Tauron Arena`, city `Kraków` and country `Poland` is geocoded
(Tauron Arena Kraków); the tests add a unique suffix to the name.

The WireMock admin API (`http://localhost:5190/__admin/requests`) shows every request the system sent.

## Running the environment

```
dotnet run --project backend/src/Platform/Sporeo.E2E.AppHost
```

| Address | What |
|---|---|
| `http://localhost:5126` | gateway |
| `http://localhost:5183` | web-admin (`npm run dev -- --mode e2e`, started by Playwright) |
| `http://localhost:5190` | provider stubs (WireMock) |
| `http://localhost:5191` | MailPit |
| `http://localhost:15166` | Aspire dashboard |

The administrator is `admin@sporeo.local` with the `identity-admin-password` from
`Sporeo.E2E.AppHost/appsettings.json`. Stop the environment with Ctrl+C: Aspire then removes its containers. A killed
process leaves them running (`docker ps`), and the next start fails on the busy ports until they are removed.
