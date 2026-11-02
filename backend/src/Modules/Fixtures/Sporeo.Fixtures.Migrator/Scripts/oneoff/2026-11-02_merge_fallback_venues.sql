-- =====================================================================================================
-- One-off cleanup: merge duplicate "fallback" venues into their real twin (Fixtures database).
--
-- WHY
--   TheSportsDB sometimes omitted the venue id, so sync created a venue with the synthetic key
--   external_provider_id = 'fallback-<slug>' next to the venue with the real provider id (e.g. '16202').
--   The code fix prevents new duplicates; this script cleans up the EXISTING ones.
--
-- WHAT IT DOES (per pair F = fallback venue, R = real venue)
--   * keeps the better LOCATION of the two. The location is one package (street, city, country, latitude,
--     longitude, location, geocoding fields) and is never mixed field by field, so the address and the
--     coordinates always describe the same place. F's package replaces R's when (see fb_location_choice):
--       - R is NOT manually edited (an administrator's correction on R always wins), and
--       - F has coordinates, and
--       - F is manually edited, OR R has no coordinates, OR F scores higher.
--     Score = filled street + filled city + coordinates (0..3). On a tie R keeps its location.
--     TheSportsDB sends only the country, so street/city come from a successful geocoding: a real venue with
--     only a country usually has no coordinates or a country-level hit (e.g. the centre of Poland).
--   * re-points ALL fixtures (also soft-deleted ones) from F to R,
--   * soft-deletes F (is_deleted/deleted_on). F keeps its external_provider_id on purpose, so the
--     deleted fallback key keeps blocking re-creation of the duplicate by sync. Nothing is hard-deleted.
--
-- PAIRING RULE
--   same external_provider_key; F.external_provider_id LIKE 'fallback-%'; R.external_provider_id NOT LIKE
--   'fallback-%'; both not deleted; names equal ignoring case and surrounding/inner whitespace; countries
--   compatible (either NULL or equal ignoring case). Only fallback venues with EXACTLY ONE such R are
--   merged. Ambiguous ones (2+ candidates) are only reported.
--
-- HOW TO RUN (psql 10+, against the Fixtures database; the whole file, never section by section)
--   The whole script is ONE transaction. Without -v apply=1 it is a full rehearsal that ends with ROLLBACK:
--   it prints the dry run, performs every step, prints the counts and checks, and changes nothing.
--   1. TAKE A BACKUP FIRST (e.g. pg_dump -Fc). Pause the sync jobs while the script runs.
--   2. Rehearse:   psql "<connection string>" -v ON_ERROR_STOP=1 -f 2026-11-02_merge_fallback_venues.sql
--   3. Apply:      psql "<connection string>" -v ON_ERROR_STOP=1 -v apply=1 -f 2026-11-02_merge_fallback_venues.sql
--   ON_ERROR_STOP makes psql stop at the first error; the open transaction is then rolled back.
--   Use psql, not a GUI client (\if and \echo are psql commands), and connect DIRECTLY to the database or
--   through a session-mode pooler: the helper views are session-local TEMP objects, so a transaction-mode
--   pooler (e.g. PgBouncer on a "pooled" port) or running parts separately fails with "fb_match does not exist".
--
-- IDEMPOTENT: after a successful run the fallback venues are soft-deleted, so they no longer match;
--   running it again changes nothing.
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

-- Everything below runs in this one transaction, so the TEMP views are visible to every step.
BEGIN;

-- ----------------------------------------------------------------------------------------------------
-- SECTION 0: helper view (session-local TEMP object, touches no data)
-- One row per (fallback venue, matching real venue); match_count = number of real candidates for F.
-- ----------------------------------------------------------------------------------------------------
CREATE OR REPLACE TEMP VIEW fb_match AS
SELECT f.id AS fallback_id,
       r.id AS real_id,
       count(*) OVER (PARTITION BY f.id) AS match_count
FROM venues f
JOIN venues r
  ON  r.external_provider_key = f.external_provider_key
  AND r.id <> f.id
WHERE NOT f.is_deleted
  AND NOT r.is_deleted
  AND f.external_provider_id LIKE 'fallback-%'
  AND r.external_provider_id IS NOT NULL
  AND r.external_provider_id NOT LIKE 'fallback-%'
  AND lower(regexp_replace(btrim(f.name), '\s+', ' ', 'g')) = lower(regexp_replace(btrim(r.name), '\s+', ' ', 'g'))
  AND (f.country IS NULL OR r.country IS NULL OR lower(btrim(f.country)) = lower(btrim(r.country)));

-- Completeness of a venue's location: filled street + filled city + coordinates (0..3).
CREATE OR REPLACE TEMP VIEW fb_location_score AS
SELECT v.id,
       (NULLIF(btrim(v.street), '') IS NOT NULL)::int
     + (NULLIF(btrim(v.city), '') IS NOT NULL)::int
     + (v.latitude IS NOT NULL AND v.longitude IS NOT NULL)::int AS score
FROM venues v;

-- One row per real venue R whose location is taken from a fallback twin (the donor); no row = R keeps its own.
-- When several fallbacks point to the same R, the most complete one wins (manual edits first, then oldest).
CREATE OR REPLACE TEMP VIEW fb_location_choice AS
SELECT DISTINCT ON (r.id)
       r.id AS real_id,
       f.id AS donor_id,
       CASE
         WHEN f.is_manually_edited                     THEN 'fallback manually edited'
         WHEN r.latitude IS NULL OR r.longitude IS NULL THEN 'real venue has no coordinates'
         ELSE 'fallback more complete (' || fs.score || ' > ' || rs.score || ')'
       END AS reason
FROM fb_match m
JOIN venues f             ON f.id = m.fallback_id
JOIN venues r             ON r.id = m.real_id
JOIN fb_location_score fs ON fs.id = f.id
JOIN fb_location_score rs ON rs.id = r.id
WHERE m.match_count = 1
  AND NOT r.is_manually_edited
  AND f.latitude IS NOT NULL AND f.longitude IS NOT NULL
  AND (f.is_manually_edited OR r.latitude IS NULL OR r.longitude IS NULL OR fs.score > rs.score)
ORDER BY r.id, f.is_manually_edited DESC, fs.score DESC, f.created_on, f.id;

-- ----------------------------------------------------------------------------------------------------
-- SECTION 1: DRY RUN (read-only, safe to run alone)
-- ----------------------------------------------------------------------------------------------------
\echo '=== 1a. Pairs that WILL be merged (location_from = whose location R keeps) ==='
SELECT f.id                    AS fallback_id,
       f.name                  AS fallback_name,
       f.external_provider_id  AS fallback_provider_id,
       r.id                    AS real_id,
       r.external_provider_id  AS real_provider_id,
       (SELECT count(*) FROM fixtures x WHERE x.venue_id = f.id) AS fixtures_to_repoint,
       rs.score                AS real_score,
       fs.score                AS fallback_score,
       CASE WHEN c.donor_id = f.id        THEN 'fallback'
            WHEN c.donor_id IS NOT NULL   THEN 'other fallback'
            ELSE 'real' END AS location_from,
       CASE WHEN c.donor_id = f.id                        THEN c.reason
            WHEN c.donor_id IS NOT NULL                   THEN 'another fallback of this venue is more complete'
            WHEN r.is_manually_edited                     THEN 'real venue manually edited'
            WHEN f.latitude IS NULL OR f.longitude IS NULL THEN 'fallback has no coordinates'
            ELSE 'real venue at least as complete' END AS reason,
       r.street AS real_street, r.city AS real_city, r.country AS real_country,
       r.latitude AS real_lat, r.longitude AS real_lon,
       f.street AS fallback_street, f.city AS fallback_city, f.country AS fallback_country,
       f.latitude AS fallback_lat, f.longitude AS fallback_lon
FROM fb_match m
JOIN venues f             ON f.id = m.fallback_id
JOIN venues r             ON r.id = m.real_id
JOIN fb_location_score fs ON fs.id = f.id
JOIN fb_location_score rs ON rs.id = r.id
LEFT JOIN fb_location_choice c ON c.real_id = r.id
WHERE m.match_count = 1
ORDER BY f.name;

\echo '=== 1b. AMBIGUOUS fallback venues (2+ real candidates) - NOT touched ==='
SELECT f.id AS fallback_id, f.name, f.external_provider_id AS fallback_provider_id,
       m.match_count, r.id AS candidate_real_id, r.external_provider_id AS candidate_provider_id
FROM fb_match m
JOIN venues f ON f.id = m.fallback_id
JOIN venues r ON r.id = m.real_id
WHERE m.match_count > 1
ORDER BY f.name, r.external_provider_id;

\echo '=== 1c. Fallback venues with NO twin - left untouched ==='
SELECT f.id, f.name, f.external_provider_id, f.country,
       (SELECT count(*) FROM fixtures x WHERE x.venue_id = f.id) AS fixtures
FROM venues f
WHERE NOT f.is_deleted
  AND f.external_provider_id LIKE 'fallback-%'
  AND NOT EXISTS (SELECT 1 FROM fb_match m WHERE m.fallback_id = f.id)
ORDER BY f.name;

-- ----------------------------------------------------------------------------------------------------
-- SECTION 2: APPLY  (kept only with -v apply=1, see the end of the file)
-- ----------------------------------------------------------------------------------------------------

-- 2a. Pairs, built once (frozen snapshot used by all following steps).
CREATE TEMP TABLE fb_pairs ON COMMIT DROP AS
SELECT fallback_id, real_id FROM fb_match WHERE match_count = 1;

-- Location decisions, frozen together with the pairs (the views read live data that the next steps change).
CREATE TEMP TABLE fb_location ON COMMIT DROP AS
SELECT real_id, donor_id FROM fb_location_choice;

DO $$ BEGIN
  RAISE NOTICE '2a. pairs to merge: %, real venues taking the location of their fallback: %',
    (SELECT count(*) FROM fb_pairs), (SELECT count(*) FROM fb_location);
END $$;

-- 2b. Location package F -> R (address + coordinates + location + geocoding fields), never field by field.
--     A fallback without an address keeps R's country so R does not lose it.
--     A manual edit on F carries over to R so sync does not overwrite the corrected location.
--     location is derived from lon/lat like VenueLocationInterceptor does (X = longitude, Y = latitude).
WITH upd AS (
  UPDATE venues r
  SET street                    = CASE WHEN f.country IS NULL THEN r.street ELSE f.street END,
      city                      = CASE WHEN f.country IS NULL THEN r.city   ELSE f.city   END,
      country                   = COALESCE(f.country, r.country),
      latitude                  = f.latitude,
      longitude                 = f.longitude,
      location                  = ST_SetSRID(ST_MakePoint(f.longitude::double precision, f.latitude::double precision), 4326)::geography,
      geocoding_status          = f.geocoding_status,
      geocoding_error_code      = f.geocoding_error_code,
      last_geocoding_attempt_on = f.last_geocoding_attempt_on,
      is_manually_edited        = r.is_manually_edited OR f.is_manually_edited,
      modified_on               = now()
  FROM fb_location l
  JOIN venues f ON f.id = l.donor_id
  WHERE r.id = l.real_id
  RETURNING r.id
)
SELECT count(*) AS venues_with_location_taken_from_fallback FROM upd;

-- 2c. Re-point fixtures (including soft-deleted ones) F -> R.
WITH upd AS (
  UPDATE fixtures x
  SET venue_id = p.real_id, modified_on = now()
  FROM fb_pairs p
  WHERE x.venue_id = p.fallback_id
  RETURNING x.id
)
SELECT count(*) AS fixtures_repointed FROM upd;

-- 2d. Soft-delete fallback venues. external_provider_key/id are kept on purpose.
WITH upd AS (
  UPDATE venues f
  SET is_deleted = true, deleted_on = now(), modified_on = now()
  FROM fb_pairs p
  WHERE f.id = p.fallback_id AND NOT f.is_deleted
  RETURNING f.id
)
SELECT count(*) AS fallback_venues_soft_deleted FROM upd;

-- 2e. Sanity check inside the transaction: abort if any fixture still references a merged fallback venue.
DO $$
DECLARE leftover bigint;
BEGIN
  SELECT count(*) INTO leftover FROM fixtures x JOIN fb_pairs p ON p.fallback_id = x.venue_id;
  IF leftover > 0 THEN
    RAISE EXCEPTION 'Aborting: % fixtures still point to merged fallback venues', leftover;
  END IF;
  RAISE NOTICE '2e. OK, no fixture references a merged fallback venue.';
END $$;

-- ----------------------------------------------------------------------------------------------------
-- SECTION 3: VERIFY (read-only, inside the transaction, before it ends). Expect 0 rows from both queries.
-- ----------------------------------------------------------------------------------------------------
\echo '=== 3a. Active fixtures pointing to a deleted venue (expect 0 rows) ==='
SELECT x.id AS fixture_id, x.venue_id, v.name, v.external_provider_id
FROM fixtures x
JOIN venues v ON v.id = x.venue_id
WHERE NOT x.is_deleted AND v.is_deleted;

\echo '=== 3b. Remaining active unambiguous pairs (expect 0 rows) ==='
SELECT fallback_id, real_id FROM fb_match WHERE match_count = 1;

-- Drop the helper views so nothing stays behind on the connection.
DROP VIEW fb_location_choice;
DROP VIEW fb_location_score;
DROP VIEW fb_match;

\if :apply
  \echo '=== COMMIT (apply = 1) ==='
  COMMIT;
\else
  \echo '=== ROLLBACK (rehearsal; run again with -v apply=1 to keep the changes) ==='
  ROLLBACK;
\endif
