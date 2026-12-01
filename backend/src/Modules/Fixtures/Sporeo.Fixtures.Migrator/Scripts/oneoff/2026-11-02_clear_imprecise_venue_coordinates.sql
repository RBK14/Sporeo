-- Sporeo - engineering thesis project
-- Copyright (c) 2026 Maciej Rybka
-- SPDX-License-Identifier: MIT

-- =====================================================================================================
-- One-off cleanup: clear imprecise venue coordinates (Fixtures database).
--
-- WHY
--   Venue geocoding used to accept area-level hits, so some venues got the coordinates of a city centre or
--   a country centre (e.g. a training pitch in Chełm with only "Poland" as address got the centre of Poland
--   near Łódź). The code now rejects such results (error code 'Geocoding.Imprecise'). This script clears the
--   coordinates ALREADY stored, so an administrator can re-geocode those venues with the bulk
--   "retry geocoding" action (which only works for venues WITHOUT coordinates).
--
-- HOW IT GUESSES (the database stores no result type, so it is a heuristic on the address; the address
--   comes from the geocoder - provider sync only overwrites the country and keeps street/city)
--   List A 'A_no_city'   : has coordinates, city NULL/blank. Almost certainly a country/region-level hit.
--                          Cleared by default.
--   List B 'B_no_street' : has coordinates, city present, street NULL/blank. May be a city-centre hit OR a
--                          correct venue in a park. Cleared ONLY with  -v clear_missing_street=1
--                          (default: NOT cleared).
--   Both lists: NOT is_deleted, NOT is_manually_edited (admin corrections are kept), latitude and
--   longitude NOT NULL.
--
-- WHAT IT DOES (per cleared venue)
--   latitude, longitude = NULL (location is a generated column, so the database clears it together with the
--   coordinates); geocoding_status = 'NotFound' (the enum is
--   stored as a string); geocoding_error_code = 'Geocoding.Imprecise'; modified_on = now().
--   The address (street, city, country) and last_geocoding_attempt_on are kept. Nothing is deleted.
--
-- HOW TO RUN (psql 10+, against the Fixtures database; the whole file, never section by section)
--   Run it AFTER 2026-11-02_merge_fallback_venues.sql (the merge keeps the better location first) and only
--   once the code with 'Geocoding.Imprecise' is deployed (the old code would accept the same area hits again).
--   The whole script is ONE transaction. Without -v apply=1 it is a full rehearsal that ends with ROLLBACK.
--   1. TAKE A BACKUP FIRST (e.g. pg_dump -Fc). Pause the sync jobs while the script runs.
--   2. Rehearse and review lists A, B and the shared coordinates (1d: many venues on one point = area hit):
--        psql "<connection string>" -v ON_ERROR_STOP=1 -f 2026-11-02_clear_imprecise_venue_coordinates.sql
--   3. Apply (list A only):
--        psql "<connection string>" -v ON_ERROR_STOP=1 -v apply=1 -f 2026-11-02_clear_imprecise_venue_coordinates.sql
--      Apply lists A and B:
--        psql "<connection string>" -v ON_ERROR_STOP=1 -v apply=1 -v clear_missing_street=1 -f 2026-11-02_clear_imprecise_venue_coordinates.sql
--      Pass the variables as 0 or 1. ON_ERROR_STOP makes psql stop at the first error; the transaction is rolled back.
--   4. Afterwards: in the admin panel run the bulk "retry geocoding" on the cleared venues (hint in 3b).
--   Use psql, not a GUI client (\if and \echo are psql commands), and connect DIRECTLY to the database or
--   through a session-mode pooler: the helper view is a session-local TEMP object, so a transaction-mode pooler
--   or running parts separately fails with "imprecise_candidates does not exist".
--
-- IDEMPOTENT: cleared venues have no coordinates any more, so they no longer match; a re-run changes nothing.
--
-- NOT part of the Migrator: it lives in Scripts/oneoff/ and the Migrator embeds only Scripts/*.sql
--   (non-recursive glob), so this file is never executed automatically.
-- =====================================================================================================

-- Default: list B is NOT cleared unless  -v clear_missing_street=1  was passed.
\if :{?clear_missing_street}
\else
  \set clear_missing_street 0
\endif
\echo 'clear_missing_street =' :clear_missing_street

-- Default: rehearsal (ROLLBACK) unless  -v apply=1  was passed.
\if :{?apply}
\else
  \set apply 0
\endif
\echo 'apply =' :apply '(0 = rehearsal, ends with ROLLBACK; 1 = COMMIT)'

-- Everything below runs in this one transaction, so the TEMP view is visible to every step.
BEGIN;

-- ----------------------------------------------------------------------------------------------------
-- SECTION 0: helper view (session-local TEMP object, touches no data)
-- One row per candidate venue; list = 'A_no_city' or 'B_no_street'.
-- ----------------------------------------------------------------------------------------------------
CREATE OR REPLACE TEMP VIEW imprecise_candidates AS
SELECT v.id,
       CASE WHEN NULLIF(btrim(v.city), '') IS NULL THEN 'A_no_city' ELSE 'B_no_street' END AS list
FROM venues v
WHERE NOT v.is_deleted
  AND NOT v.is_manually_edited
  AND v.latitude IS NOT NULL
  AND v.longitude IS NOT NULL
  AND (   NULLIF(btrim(v.city), '') IS NULL
       OR NULLIF(btrim(v.street), '') IS NULL);

-- ----------------------------------------------------------------------------------------------------
-- SECTION 1: DRY RUN (read-only, safe to run alone)
-- ----------------------------------------------------------------------------------------------------
\echo '=== 1a. List A (no city) - cleared by default ==='
SELECT v.id, v.name, v.external_provider_id, v.street, v.city, v.country,
       v.latitude, v.longitude, v.geocoding_status,
       (SELECT count(*) FROM fixtures x WHERE x.venue_id = v.id) AS fixtures
FROM imprecise_candidates c
JOIN venues v ON v.id = c.id
WHERE c.list = 'A_no_city'
ORDER BY v.country, v.name;

\echo '=== 1b. List B (city present, no street) - cleared ONLY with -v clear_missing_street=1 ==='
SELECT v.id, v.name, v.external_provider_id, v.street, v.city, v.country,
       v.latitude, v.longitude, v.geocoding_status,
       (SELECT count(*) FROM fixtures x WHERE x.venue_id = v.id) AS fixtures
FROM imprecise_candidates c
JOIN venues v ON v.id = c.id
WHERE c.list = 'B_no_street'
ORDER BY v.country, v.city, v.name;

\echo '=== 1c. Counts per list ==='
SELECT list, count(*) AS venues FROM imprecise_candidates GROUP BY list ORDER BY list;

\echo '=== 1d. HINT (read-only): coordinate pairs shared by 2+ active venues - many venues on one point = area hit ==='
SELECT v.latitude, v.longitude, count(*) AS venues,
       count(*) FILTER (WHERE c.id IS NOT NULL) AS venues_in_candidate_lists,
       string_agg(v.name, '; ' ORDER BY v.name) AS names
FROM venues v
LEFT JOIN imprecise_candidates c ON c.id = v.id
WHERE NOT v.is_deleted
  AND v.latitude IS NOT NULL AND v.longitude IS NOT NULL
GROUP BY v.latitude, v.longitude
HAVING count(*) >= 2
ORDER BY count(*) DESC, v.latitude, v.longitude;

-- ----------------------------------------------------------------------------------------------------
-- SECTION 2: APPLY  (kept only with -v apply=1, see the end of the file)
-- ----------------------------------------------------------------------------------------------------

-- 2a. Candidates to clear, built once (frozen snapshot used by all following steps).
--     List B is included only when clear_missing_street = 1.
CREATE TEMP TABLE imprecise_to_clear ON COMMIT DROP AS
SELECT id, list
FROM imprecise_candidates
WHERE list = 'A_no_city'
   OR (list = 'B_no_street' AND :clear_missing_street = 1);

DO $$ BEGIN
  RAISE NOTICE '2a. venues to clear: % (list A: %, list B: %)',
    (SELECT count(*) FROM imprecise_to_clear),
    (SELECT count(*) FROM imprecise_to_clear WHERE list = 'A_no_city'),
    (SELECT count(*) FROM imprecise_to_clear WHERE list = 'B_no_street');
END $$;

-- 2b. Clear the coordinates. The generated location goes together with them; the address and
--     last_geocoding_attempt_on are kept. The admin retry action picks the venues up again.
WITH upd AS (
  UPDATE venues v
  SET latitude             = NULL,
      longitude            = NULL,
      geocoding_status     = 'NotFound',
      geocoding_error_code = 'Geocoding.Imprecise',
      modified_on          = now()
  FROM imprecise_to_clear t
  WHERE v.id = t.id
    AND NOT v.is_deleted
    AND NOT v.is_manually_edited
    AND v.latitude IS NOT NULL
    AND v.longitude IS NOT NULL
  RETURNING v.id
)
SELECT count(*) AS venues_coordinates_cleared FROM upd;

-- 2c. Sanity check inside the transaction: abort if a cleared venue still has coordinates or a location.
DO $$
DECLARE leftover bigint;
BEGIN
  SELECT count(*) INTO leftover
  FROM venues v JOIN imprecise_to_clear t ON t.id = v.id
  WHERE v.latitude IS NOT NULL OR v.longitude IS NOT NULL OR v.location IS NOT NULL;
  IF leftover > 0 THEN
    RAISE EXCEPTION 'Aborting: % cleared venues still have coordinates or a location', leftover;
  END IF;
  RAISE NOTICE '2c. OK, no cleared venue has coordinates or a location left.';
END $$;

-- ----------------------------------------------------------------------------------------------------
-- SECTION 3: VERIFY (read-only, inside the transaction, before it ends)
-- ----------------------------------------------------------------------------------------------------
\echo '=== 3a. Remaining candidates in the applied lists (expect 0 rows) ==='
SELECT c.list, v.id, v.name, v.street, v.city, v.country, v.latitude, v.longitude
FROM imprecise_candidates c
JOIN venues v ON v.id = c.id
WHERE c.list = 'A_no_city'
   OR (c.list = 'B_no_street' AND :clear_missing_street = 1)
ORDER BY c.list, v.name;

\echo '=== 3b. HINT: cleared venues for the admin retry-geocoding filter (status NotFound + error code) ==='
SELECT v.id, v.name, v.external_provider_id, v.street, v.city, v.country,
       v.geocoding_status, v.geocoding_error_code, v.modified_on
FROM venues v
WHERE NOT v.is_deleted
  AND v.geocoding_status = 'NotFound'
  AND v.geocoding_error_code = 'Geocoding.Imprecise'
ORDER BY v.country, v.city, v.name;

-- Drop the helper view so nothing stays behind on the connection.
DROP VIEW imprecise_candidates;

\if :apply
  \echo '=== COMMIT (apply = 1) ==='
  COMMIT;
\else
  \echo '=== ROLLBACK (rehearsal; run again with -v apply=1 to keep the changes) ==='
  ROLLBACK;
\endif
