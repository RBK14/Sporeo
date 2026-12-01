# Fixtures

[Backend README](../README.md)

## Admin catalog

TheSportsDB sits behind Cloudflare, which limits requests per IP address regardless of the key, so only `fixtures-worker` calls it: the client, the key, the rate limiter (`ExternalProviders:TheSportsDb:RequestsPerMinute`) and the `thesportsdb` health check are registered there alone. The Fixtures API gets no key.

- `CatalogRefreshJob` (Quartz, `Worker:CatalogRefreshCron`, by default every 12 hours) fetches the sports and leagues and caches them in Redis (`fixtures:catalog:{provider}:*`) without expiration. A failed refresh keeps the last catalog. On start the worker fires the job once and it skips if the catalog is already cached.
- `GET api/v1/admin/catalogs` only reads that cache. Until the worker has filled it, it answers `503` with `Catalog.Unavailable` and `Retry-After: 60`.
- `POST api/v1/admin/catalogs/refresh` answers `202` and sends `CatalogRefreshRequestedMessage` through the outbox to `fixtures-catalog-refresh-requested`; the worker fires the job, which ignores a request within 5 minutes of the last call to TheSportsDB, failed or not, so repeated requests during an outage do not spend the request budget the fixture sync shares.
- The job reports `fixtures.catalog.refreshes.completed`, `.skipped` and `.failed`, tagged with `mode` (`Scheduled`, `IfEmpty`, `Manual`), apart from the fixture sync metrics.
- The rate limiter lives in the memory of one worker. With several workers calling TheSportsDB in parallel it would need to move to Redis.

## Quartz schema

The Fixtures migrator also owns the Quartz schema, in the `quartz` database (public schema). On an empty database it runs the official Quartz.NET 4.6.0 PostgreSQL schema script (`tables_postgres.sql`), and on every run it applies the upgrade scripts listed in `DatabaseInitializer.QuartzUpgradeScripts`, each in its own transaction. The list starts from 4.6.0 and is empty for now. The Worker validates the schema at startup, so it refuses to start on one the migrator has not brought up to date. When Quartz is upgraded, put the release's required scripts from `database/migrations/` of Quartz.NET in `Sporeo.Fixtures.Migrator/Scripts` and add them to the list. They check before they alter, so they do nothing on an up-to-date schema.
