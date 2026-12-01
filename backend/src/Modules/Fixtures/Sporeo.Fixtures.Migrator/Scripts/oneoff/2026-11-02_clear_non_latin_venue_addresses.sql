-- Sporeo - engineering thesis project
-- Copyright (c) 2026 Maciej Rybka
-- SPDX-License-Identifier: MIT

-- =====================================================================================================
-- One-off cleanup: clear the geocoding of venues whose address is not in Latin script (Fixtures database).
--
-- WHY
--   Geocoding used to return the address in the local language, so some venues got e.g. an Arabic address
--   (Bahrain International Circuit: street 'شارع خليج البحرين', city 'الزلاق', country 'البحرين'). The geocoders
--   now ask for English ('Language: en' in the Location settings, deployed together with the v2 geocoding cache
--   keys, so the cache holds no old local-language address). This script clears the geocoding of the venues
--   ALREADY stored with such an address, so an administrator can re-geocode them with the bulk
--   "retry geocoding" action (which only works for venues WITHOUT coordinates). A successful retry overwrites
--   street, city and country with the English address returned by the geocoder.
--
-- HOW IT GUESSES
--   "Not English" cannot be detected in SQL, so the script looks for letters of NON-LATIN scripts in street,
--   city or country: Greek, Cyrillic, Armenian, Hebrew, Arabic, Indic, Thai, Georgian, Ethiopic, CJK, Hangul,
--   kana, and the Hebrew/Arabic presentation forms. Latin with diacritics (e.g. 'Łódź', 'São Paulo') is NOT
--   matched - an English geocoder answer keeps those names too.
--   List A 'A_geocoded'        : has coordinates, NOT is_manually_edited. Cleared.
--   List B 'B_manually_edited' : is_manually_edited (with or without coordinates). NOT cleared - a retry keeps
--                                a manually entered address, so the administrator must fix the address by hand.
--   List C 'C_no_coordinates'  : no coordinates, NOT is_manually_edited. NOT changed - the bulk retry already
--                                accepts them, it will replace the address once it finds the venue.
--   All lists: NOT is_deleted.
--
-- WHAT IT DOES (per list A venue)
--   latitude, longitude = NULL (location is a generated column, so the database clears it together with the
--   coordinates); geocoding_status = 'NotFound' (the enum is
--   stored as a string); geocoding_error_code = 'Geocoding.NonLatinAddress' (a marker for this cleanup only, the
--   retry clears it); modified_on = now().
--   The address is kept as the retry query (the geocoders understand it and answer in English).
--   last_geocoding_attempt_on is kept. Nothing is deleted.
--
-- HOW TO RUN (psql 10+, against the Fixtures database; the whole file, never section by section)
--   Run it only once the code with 'Language: en' and the v2 geocoding cache keys is deployed (the old code
--   would return the local-language address again).
--   The whole script is ONE transaction. Without -v apply=1 it is a full rehearsal that ends with ROLLBACK.
--   1. TAKE A BACKUP FIRST (e.g. pg_dump -Fc). Pause the sync jobs while the script runs.
--   2. Rehearse and review lists A, B and C:
--        psql "<connection string>" -v ON_ERROR_STOP=1 -f 2026-11-02_clear_non_latin_venue_addresses.sql
--   3. Apply (list A):
--        psql "<connection string>" -v ON_ERROR_STOP=1 -v apply=1 -f 2026-11-02_clear_non_latin_venue_addresses.sql
--      Pass the variable as 0 or 1. ON_ERROR_STOP makes psql stop at the first error; the transaction is rolled back.
--   4. Afterwards: in the admin panel run the bulk "retry geocoding" on the venues without coordinates
--      (lists A and C, hint in 3b) and fix list B by hand.
--   Use psql, not a GUI client (\if and \echo are psql commands), and connect DIRECTLY to the database or
--   through a session-mode pooler: the helper view is a session-local TEMP object, so a transaction-mode pooler
--   or running parts separately fails with "non_latin_candidates does not exist".
--
-- IDEMPOTENT: cleared venues have no coordinates any more, so they no longer match list A; a re-run changes nothing.
--
-- NOT part of the Migrator: it lives in Scripts/oneoff/ and the Migrator embeds only Scripts/*.sql
--   (non-recursive glob), so this file is never executed automatically.
-- =====================================================================================================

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
-- One row per venue with a non-Latin letter in street, city or country; list = 'A_geocoded',
-- 'B_manually_edited' or 'C_no_coordinates'.
-- Ranges: U+0370-1CFF Greek..Cyrillic ext C (incl. Armenian, Hebrew, Arabic, Indic, Thai, Georgian, Hangul jamo,
--   Ethiopic), U+2C80-2DFF Coptic..Cyrillic ext A, U+2E80-D7FF CJK, kana, Hangul, U+F900-FAFF CJK compatibility,
--   U+FB1D-FDFF and U+FE70-FEFE Hebrew/Arabic presentation forms, U+FF66-FFDC half-width kana and Hangul.
-- ----------------------------------------------------------------------------------------------------
CREATE OR REPLACE TEMP VIEW non_latin_candidates AS
SELECT v.id,
       CASE
         WHEN v.is_manually_edited THEN 'B_manually_edited'
         WHEN v.latitude IS NOT NULL AND v.longitude IS NOT NULL THEN 'A_geocoded'
         ELSE 'C_no_coordinates'
       END AS list
FROM venues v
WHERE NOT v.is_deleted
  AND concat_ws(' ', v.street, v.city, v.country)
      ~ '[Ͱ-᳿Ⲁ-ⷿ⺀-퟿豈-﫿יִ-﷿ﹰ-﻾ｦ-ￜ]';

-- ----------------------------------------------------------------------------------------------------
-- SECTION 1: DRY RUN (read-only, safe to run alone)
-- ----------------------------------------------------------------------------------------------------
\echo '=== 1a. List A (geocoded, non-Latin address) - cleared ==='
SELECT v.id, v.name, v.external_provider_id, v.street, v.city, v.country,
       v.latitude, v.longitude, v.geocoding_status,
       (SELECT count(*) FROM fixtures x WHERE x.venue_id = v.id) AS fixtures
FROM non_latin_candidates c
JOIN venues v ON v.id = c.id
WHERE c.list = 'A_geocoded'
ORDER BY v.country, v.city, v.name;

\echo '=== 1b. List B (manually edited, non-Latin address) - NOT cleared, fix the address by hand ==='
SELECT v.id, v.name, v.external_provider_id, v.street, v.city, v.country,
       v.latitude, v.longitude, v.geocoding_status
FROM non_latin_candidates c
JOIN venues v ON v.id = c.id
WHERE c.list = 'B_manually_edited'
ORDER BY v.country, v.city, v.name;

\echo '=== 1c. List C (no coordinates, non-Latin address) - NOT changed, the bulk retry already accepts them ==='
SELECT v.id, v.name, v.external_provider_id, v.street, v.city, v.country,
       v.geocoding_status, v.geocoding_error_code
FROM non_latin_candidates c
JOIN venues v ON v.id = c.id
WHERE c.list = 'C_no_coordinates'
ORDER BY v.country, v.city, v.name;

\echo '=== 1d. Counts per list ==='
SELECT list, count(*) AS venues FROM non_latin_candidates GROUP BY list ORDER BY list;

-- ----------------------------------------------------------------------------------------------------
-- SECTION 2: APPLY  (kept only with -v apply=1, see the end of the file)
-- ----------------------------------------------------------------------------------------------------

-- 2a. Candidates to clear, built once (frozen snapshot used by all following steps).
CREATE TEMP TABLE non_latin_to_clear ON COMMIT DROP AS
SELECT id
FROM non_latin_candidates
WHERE list = 'A_geocoded';

DO $$ BEGIN
  RAISE NOTICE '2a. venues to clear: %', (SELECT count(*) FROM non_latin_to_clear);
END $$;

-- 2b. Clear the coordinates. The generated location goes together with them; the address and
--     last_geocoding_attempt_on are kept. The admin retry action picks the venues up again.
WITH upd AS (
  UPDATE venues v
  SET latitude             = NULL,
      longitude            = NULL,
      geocoding_status     = 'NotFound',
      geocoding_error_code = 'Geocoding.NonLatinAddress',
      modified_on          = now()
  FROM non_latin_to_clear t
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
  FROM venues v JOIN non_latin_to_clear t ON t.id = v.id
  WHERE v.latitude IS NOT NULL OR v.longitude IS NOT NULL OR v.location IS NOT NULL;
  IF leftover > 0 THEN
    RAISE EXCEPTION 'Aborting: % cleared venues still have coordinates or a location', leftover;
  END IF;
  RAISE NOTICE '2c. OK, no cleared venue has coordinates or a location left.';
END $$;

-- ----------------------------------------------------------------------------------------------------
-- SECTION 3: VERIFY (read-only, inside the transaction, before it ends)
-- ----------------------------------------------------------------------------------------------------
\echo '=== 3a. Remaining list A candidates (expect 0 rows) ==='
SELECT v.id, v.name, v.street, v.city, v.country, v.latitude, v.longitude
FROM non_latin_candidates c
JOIN venues v ON v.id = c.id
WHERE c.list = 'A_geocoded'
ORDER BY v.name;

\echo '=== 3b. HINT: venues for the admin retry-geocoding action (non-Latin address, no coordinates, not manually edited) ==='
SELECT v.id, v.name, v.external_provider_id, v.street, v.city, v.country,
       v.geocoding_status, v.geocoding_error_code, v.modified_on
FROM non_latin_candidates c
JOIN venues v ON v.id = c.id
WHERE c.list = 'C_no_coordinates'
ORDER BY v.country, v.city, v.name;

-- Drop the helper view so nothing stays behind on the connection.
DROP VIEW non_latin_candidates;

\if :apply
  \echo '=== COMMIT (apply = 1) ==='
  COMMIT;
\else
  \echo '=== ROLLBACK (rehearsal; run again with -v apply=1 to keep the changes) ==='
  ROLLBACK;
\endif
