# Sporeo Backend

Modular .NET 10 backend for Sporeo fixtures: catalog administration, fixture queries, external provider sync, and Aspire orchestration.

## Structure

- `src/BuildingBlocks` — shared domain/application/infrastructure primitives (Result, MediatR behaviors, the event bus with its outbox)
- `src/Modules/Fixtures` — Fixtures bounded context (Api, Application, Domain, Contracts, Infrastructure, Worker, Migrator)
- `src/Modules/Location` — Location service: geocoding through Nominatim with a fallback to Wikidata (CC0) when Nominatim cannot locate a venue (a sports venue item with a coordinate location; a Wikidata hit gives coordinates only and keeps the venue address from the fixture provider), and one Redis cache shared by both providers (Api, Core, Infrastructure, Messaging.Contracts, Migrator). The Fixtures Worker sends it `GeocodeVenueIntegrationCommand` over RabbitMQ (MassTransit) and receives the outcome as an integration event. Those messages live in `Sporeo.Location.Messaging.Contracts`, the only Location project other services may reference; the Location inbox and outbox live in the `location` database on PostgreSQL.
- `src/Modules/Identity` — Identity service: user accounts and the tokens other services trust (Api, Contracts, Core, Infrastructure, Messaging.Contracts, Migrator, AdminCli). Its tables live in the `identity` schema of the `identity` database on PostgreSQL, together with their own EF migrations history. The user profiles, kept apart to move to a future users service, live in the `profile` schema of the same database with a migrations history of their own (`ProfileDbContext`), so every `dotnet ef` command in `Sporeo.Identity.Infrastructure` names its context: `--context IdentityDbContext` or `--context ProfileDbContext`. `Sporeo.Identity.Messaging.Contracts` is the only Identity project other services may reference.
- `src/Platform` — Aspire AppHost, ServiceDefaults and the API gateway (`Sporeo.Gateway`, see [Gateway](#gateway))
- `tests` — unit and integration tests mirroring the source layout

### Port naming

Interfaces that Application/Core declares and Infrastructure implements are named after what they do:

| Role | Suffix | Examples |
|---|---|---|
| Operations over a library or an external service | `*Service` | `IAccountService` (ASP.NET Core Identity), `IGeocodingService` (Nominatim) |
| The module's own data | `*Repository` for writes, `*ReadStore` for reads | `ILeagueRepository`, `ILeagueReadStore`, `IUserProfileRepository` |
| One capability | the agent noun of its verb | `IEmailSender`, `ISessionRevoker` |
| An external API | `*Gateway` or `*Client` | `IExternalProviderGateway`, `IExternalProviderCatalogClient` |

## Prerequisites

- .NET 10 SDK
- Docker (optional for Aspire: PostgreSQL, Redis, RabbitMQ; required for the Fixtures, Location and Identity integration tests)

## Local development

```bash
cd backend
dotnet restore Sporeo.slnx
dotnet build Sporeo.slnx
dotnet test Sporeo.slnx
```

The Fixtures, Location and Identity integration tests run on PostgreSQL with PostGIS. Each test run starts a `postgis/postgis:18-3.6-alpine` container through Testcontainers (`tests/Shared/Sporeo.Testing`, `Postgres` folder), the same image as the AppHost and the same major version as production, so Docker must be running for them (CI runners have Docker).

Run the full stack with Aspire:

```bash
cd backend/src/Platform/Sporeo.AppHost
dotnet run
```

The AppHost starts PostgreSQL 18 with PostGIS (`postgis/postgis:18-3.6-alpine`, one server with the databases `fixtures`, `quartz`, `location` and `identity`), Redis, RabbitMQ, MailPit, the one-shot migrators `fixtures-migrator`, `location-migrator` and `identity-migrator`, then the Identity API, the Location API and the Fixtures API and Worker, and last the gateway at `http://localhost:5026`, the address the clients use. The `identity-admin-cli` resource stays stopped until started from the dashboard; see [Administrators](#administrators).

The migrators and the administrator CLI are console applications of their own (`Sporeo.Fixtures.Migrator`, `Sporeo.Location.Migrator`, `Sporeo.Identity.Migrator`, `Sporeo.Identity.AdminCli`): they have no endpoints, and the APIs and the Worker only serve. Each is run by one AppHost resource only and no two resources share a port (see the comment in `Sporeo.AppHost`).

The Fixtures migrator also owns the Quartz schema, in the `quartz` database (public schema). On an empty database it runs the official Quartz.NET 4.6.0 PostgreSQL schema script (`tables_postgres.sql`), and on every run it applies the upgrade scripts listed in `DatabaseInitializer.QuartzUpgradeScripts`, each in its own transaction. The list starts from 4.6.0 and is empty for now. The Worker validates the schema at startup, so it refuses to start on one the migrator has not brought up to date. When Quartz is upgraded, put the release's required scripts from `database/migrations/` of Quartz.NET in `Sporeo.Fixtures.Migrator/Scripts` and add them to the list. They check before they alter, so they do nothing on an up-to-date schema.

All PostgreSQL databases (`fixtures`, `quartz`, `location`, `identity`) use snake_case names without quotes: tables, columns and indexes, including the ASP.NET Identity and OpenIddict tables (`identity.asp_net_users`, `identity.open_iddict_tokens`), `profile.user_profiles` and the MassTransit outbox and inbox (`outbox_message`, `outbox_state`, `inbox_state`). The naming comes from `UsePostgres` in BuildingBlocks; `__EFMigrationsHistory` keeps its name. `DateTimeOffset` values are stored in UTC, and the API returns them with `+00:00`. The Location, Identity and Fixtures migrations are fresh `InitialCreate` migrations, so a local database created before this naming does not match them: drop it (or delete the `postgres-data` volume) before starting the AppHost. Data is not migrated: Fixtures refills itself through synchronization and an administrator marks the monitored leagues again, and Identity accounts are created again (the development administrator by the migrator, others with `--create-admin`).

## Configuration

Secrets and connection strings belong in user secrets or environment variables (not committed). Typical keys:

- `ConnectionStrings:fixtures-db`
- `ConnectionStrings:quartz-db`
- `ConnectionStrings:location-db`
- `ConnectionStrings:identity-db`
- `Identity:Tokens:Issuer` and, outside Development, `Identity:Tokens:Certificates:*` — see [Identity tokens](#identity-tokens).
- `Authentication:Jwt:Authority` — required by the Fixtures API, see [Authentication in resource services](#authentication-in-resource-services).
- `Email:Smtp:*` and `Identity:Frontend:BaseUrl` — see [E-mail](#e-mail).
- `ForwardedHeaders:KnownProxies` and `ForwardedHeaders:KnownNetworks` — the trusted proxies of the gateway and of the Identity and Location APIs, see [Forwarded headers](#forwarded-headers).
- `ConnectionStrings:redis`
- `ConnectionStrings:rabbitmq`
- `ExternalProviders:TheSportsDb:ApiKey` — required by the Fixtures worker only, see [Admin catalog](#admin-catalog).
- `Geocoding:Nominatim:UserAgent` and `Geocoding:Wikidata:UserAgent` — optional, with working defaults: the identifying User-Agent both providers require (the Nominatim usage policy and the Wikimedia User-Agent policy). It must name a contact; placeholders such as `example.com` are rejected at startup, and Wikimedia limits or rejects (`403`) clients without one. Neither provider needs an API key; both get one request at a time, at least one second apart.
- `Parameters:identity-admin-password` (AppHost user secret) — password of the development administrator `admin@sporeo.local`, seeded by `identity-migrator`. It must meet the password rules (`Identity:Accounts:Password`, by default at least 8 characters with a digit, a lowercase and an uppercase letter), or the migrator fails: `dotnet user-secrets set Parameters:identity-admin-password "<password>" --project src/Platform/Sporeo.AppHost`.
- `Parameters:postgres-password` (AppHost user secret) — password of the `postgres` resource, which hosts the `fixtures`, `quartz`, `location` and `identity` databases (data volume `postgres-data`). An existing volume keeps the password it was created with, so delete the volume to change it: `dotnet user-secrets set Parameters:postgres-password "<password>" --project src/Platform/Sporeo.AppHost`.
- `Search:Google:ApiKey` — required: the Location API does not start without it. The AppHost passes the `google-places-apikey` secret parameter. The key needs Places API (New) enabled; restrict it to that API and set a daily quota in Google Cloud, because every location search request is billed.

The location search endpoints (`api/v1/locations/*`) are public, so each client IP is limited separately (`Search:RateLimiting`, by default 30 suggestion requests per 10 seconds and 10 details requests per minute) and gets `429` with `Retry-After` above the limit. Behind the gateway the limit counts the real client only when the gateway is a trusted proxy of the service (see [Forwarded headers](#forwarded-headers)); otherwise all clients share one limit.

The Identity migrator always seeds the `Admin` and `User` roles. The administrator account (`Identity:Seed`, display name `Identity:Seed:AdminDisplayName`, by default `Administrator`) is seeded only when the AppHost runs locally; an existing account is never changed, so its password and roles survive later migrations. The migrator refuses to run with `Identity:Seed:Enabled` outside Development: on other environments the first administrator is created with the [administrator CLI](#administrators). Failed sign-ins lock an account for 15 minutes after 5 attempts (`Identity:Accounts:Lockout`).

### Identity tokens

`POST /connect/token` (OpenIddict) signs in with the `password` grant and renews sessions with the `refresh_token` grant. It answers errors in the OAuth format (`error`, `error_description`); a failed sign-in or refresh is always `invalid_grant`, so it also carries `error_code` with the stable code of the case (`SignIn.InvalidCredentials`, `SignIn.LockedOut`, `SignIn.EmailNotConfirmed`, `SignIn.SessionExpired`), which clients should tell the cases apart by rather than by the description. It is described by discovery (`/.well-known/openid-configuration`, keys at `/.well-known/jwks`), not by OpenAPI. The clients are public and keep no secret: `sporeo-web` and `sporeo-mobile`; the Identity migrator creates or updates them.

```bash
# Sign in; offline_access asks for a refresh token.
curl -X POST http://localhost:5026/connect/token \
  -d grant_type=password -d client_id=sporeo-web -d scope=offline_access \
  -d username=admin@sporeo.local -d "password=<identity-admin-password>"

# Renew the session; the response carries a new refresh token, the old one is spent.
curl -X POST http://localhost:5026/connect/token \
  -d grant_type=refresh_token -d client_id=sporeo-web -d "refresh_token=<refresh_token>"
```

- The access token is a signed, unencrypted JWT with `sub`, `email`, `role` and `aud=sporeo-api`; resource services validate it with JwtBearer against the Identity issuer. The `Admin` role is issued only to `sporeo-web`, the client of the administration panel: tokens of `sporeo-mobile` carry `User` at most, also for administrators.
- Lifetimes (`Identity:Tokens`): the access token lasts 10 minutes, the refresh token 14 days (1 day when it carries `Admin`). Each refresh issues a new refresh token with the full lifetime, so an active session does not expire. A spent refresh token used again after 30 seconds (`RefreshTokenReuseLeeway`, for concurrent refreshes) revokes the whole session. Every refresh checks that the account still exists and has not ended its sessions (its security stamp is unchanged), and reads its roles again. A lockout after failed sign-ins only stops new sign-ins and does not end existing sessions, so nobody can sign another user out by guessing their password.
- `Identity:Tokens:Issuer` is required and must be the public address of the gateway, the only address the clients know, so the discovery document lists its endpoints (`token_endpoint`, `jwks_uri`) under the gateway too. The AppHost sets it from the `gateway` endpoint only when it runs locally; a published deployment sets `Identity__Tokens__Issuer` to the public HTTPS address of the gateway itself. Requests sent to `identity-api` directly still get tokens with the same `iss`.
- Development uses the OpenIddict development certificates and allows plain HTTP. Other environments need a signing and an encryption certificate, shared by all instances, as base64 PFX files with their passwords (secrets): `Identity__Tokens__Certificates__Signing__Base64`, `..__Signing__Password`, `..__Encryption__Base64`, `..__Encryption__Password`. Behind the gateway TLS ends before the service, so OpenIddict accepts a request only when `X-Forwarded-Proto: https` comes from a trusted proxy (see [Forwarded headers](#forwarded-headers)); otherwise it answers `invalid_request` (ID2083).
- `/connect/token` is limited per client IP (behind the gateway, the address from its forwarded headers) and answers `429` with `Retry-After` above the limit. Sign-ins (`Identity:RateLimiting:Password`, by default 10 requests per minute) and refreshes (`Identity:RateLimiting:Refresh`, by default 300 per minute) are counted apart: behind carrier-grade NAT many users share one address and each refreshes every few minutes, so a sign-in limit would end their sessions.

#### Signing out

```bash
# Sign one device out: revoke its refresh token (RFC 7009); answers 200.
curl -X POST http://localhost:5026/connect/revoke \
  -d client_id=sporeo-web -d token_type_hint=refresh_token -d "token=<refresh_token>"

# Sign out of every device: revokes all refresh tokens of the user and changes its security stamp.
curl -X POST http://localhost:5026/api/v1/me/sessions/revoke -H "Authorization: Bearer <access_token>"
```

- `/connect/revoke` is answered by OpenIddict itself, in the OAuth format and without OpenAPI. A client revokes only its own tokens: a token received by another client stays valid.
- `POST /api/v1/me/sessions/revoke` answers `204`, or `401` without a valid access token. The Identity service validates its access tokens locally with OpenIddict (same audience as JwtBearer in resource services), not through discovery.
- Revocation ends refresh tokens only: an access token already issued stays valid until it expires, at most 10 minutes. The same holds when a password reset, an administrator change or an account deletion ends the sessions.

#### Registration

```bash
# Create an account; answers 201 with {"userId": "..."} and no tokens. Sign in through /connect/token afterwards.
curl -X POST http://localhost:5026/api/v1/auth/register -H "Content-Type: application/json" \
  -d '{"email":"player@sporeo.local","password":"Player123","displayName":"Player"}'
```

- Sign-up always grants the `User` role; the request has no role field, and an over-posted one is ignored. The display name is trimmed and must be 2–50 characters; the password follows `Identity:Accounts:Password`. Errors are ProblemDetails: `400` with the fields at fault, `409` (`Account.EmailTaken`) for an address that already has an account.
- `409` tells that an account exists for the address. That is accepted for the MVP; the rate limit makes probing and bulk account creation slow: `Identity:RateLimiting:Register`, by default 20 sign-ups per 10 minutes per client IP, then `429` with `Retry-After`. The limit is not lower because behind carrier-grade NAT many people share one address; a CAPTCHA or a global limit is planned after the MVP.
- Every created account (sign-up, the development seed and later the administrator CLI) publishes `UserRegisteredIntegrationEvent` (`Sporeo.Identity.Messaging.Contracts`) through the MassTransit outbox in `identity.outbox_message`, in the same transaction as the account; its message id is the account id. The event carries the e-mail address and the display name, so `_error` queues holding it must be cleared periodically. The migrator records the seeded administrator's event without starting the bus (it needs only `ConnectionStrings:rabbitmq`, the same as `identity-api`, because the outbox stores addresses built from it); `identity-api` delivers it once it runs. A local `Identity` database seeded before this change has an administrator without that event: drop the database (or the `postgres-data` volume) to have it seeded again.

#### Password reset

```bash
# Ask for a link; answers 202 whether the address has an account or not.
curl -X POST http://localhost:5026/api/v1/auth/forgot-password -H "Content-Type: application/json" \
  -d '{"email":"player@sporeo.local"}'

# Set the new password with the userId and token query parameters of the link; answers 204.
curl -X POST http://localhost:5026/api/v1/auth/reset-password -H "Content-Type: application/json" \
  -d '{"userId":"<userId>","token":"<token>","newPassword":"NewPlayer123"}'
```

- `forgot-password` e-mails a link to the `reset-password` page of the frontend (`Identity:Frontend`) when an account uses the address, and answers `202` either way; a malformed address gets `400`. The e-mail is sent while the request waits, never through the outbox, so the token is not saved anywhere or carried by the broker. A failed delivery is logged and still answered with `202`. The account's answer waits for the mail server, so its timing may tell that the account exists; sending in the background is planned after the MVP.
- The link is valid for 1 hour (`Identity:Accounts:PasswordReset:TokenLifespan`, 5 minutes to 1 day) and works once: the reset changes the security stamp, which spends the token. `reset-password` answers `400` with `Account.InvalidResetToken` for a link that is malformed, expired, used already or meant for another account, and `400` with the `NewPassword` field for a password that breaks `Identity:Accounts:Password`; that answer leaves the link valid.
- A reset ends every session of the account, like `POST /api/v1/me/sessions/revoke` (access tokens already issued stay valid until they expire), lifts a lockout after failed sign-ins, since the link proves the owner has the mailbox, and e-mails a "password changed" notice without a link.
- Limits per client IP: `Identity:RateLimiting:ForgotPassword` (10 requests per 15 minutes) and `Identity:RateLimiting:ResetPassword` (20 per 10 minutes), then `429` with `Retry-After`. Nothing yet limits the e-mails to one address requested from many IPs; a limit per account is planned after the MVP.
- The tokens are protected with ASP.NET Core Data Protection, whose key ring is kept in `identity.data_protection_keys`, so a restart or another instance still accepts the links already sent. Outside Development the keys are encrypted with the encryption certificate of the token server (`Identity__Tokens__Certificates__Encryption__*`); `identity-api` does not start without it. Keys written with a certificate are readable only with it, so after rotating that certificate, links sent before stop working, and the key ring must be re-created if the old certificate is gone.
- The frontend page must keep the token private as described under [E-mail](#e-mail).

#### E-mail confirmation

```bash
# Confirm the address with the userId and token query parameters of the link; answers 204.
curl -X POST http://localhost:5026/api/v1/auth/confirm-email -H "Content-Type: application/json" \
  -d '{"userId":"<userId>","token":"<token>"}'

# Ask for a new link; answers 202 whether the address has an unconfirmed account or not.
curl -X POST http://localhost:5026/api/v1/auth/resend-confirmation -H "Content-Type: application/json" \
  -d '{"email":"player@sporeo.local"}'
```

- After every sign-up the Identity consumer of `UserRegisteredIntegrationEvent` on the `identity-email-confirmation` queue e-mails a link to the `confirm-email` page of the frontend (`Identity:Frontend`). The consumer creates the token only when it sends the e-mail, so the token is never in the event, the outbox or the broker. Accounts created confirmed (the development seed, `--create-admin`) and accounts deleted meanwhile get no e-mail. A failed delivery is retried (`EventBus:Retry`) and then lands in `identity-email-confirmation_error`, which holds the e-mail address like the other `_error` queues of the event; sign-up never waits for the mail server. An event delivered again after the e-mail went out sends a second, equally valid link.
- `Identity:Accounts:EmailConfirmation:Required` (default `false`) decides whether the address must be confirmed: while it is on, `/connect/token` answers `invalid_grant` with `error_code` `SignIn.EmailNotConfirmed` to a sign-in of an unconfirmed account with the right password and to a refresh of its session, so the apps can offer a new link. A wrong password is answered as for any account, so the answer tells nothing to someone who does not know it. `forgot-password` sends no link to an unconfirmed address either. The confirmation e-mail goes out with the flag off as well.
- Before turning the flag on in an environment with existing accounts: accounts registered while it was off are unconfirmed and can no longer sign in until they confirm through `resend-confirmation`; their open sessions end at the next refresh, so within the lifetime of an access token (10 minutes).
- The link is valid for 1 day (`Identity:Accounts:EmailConfirmation:TokenLifespan`, 1 hour to 7 days) and is protected with the same Data Protection keys as the password reset links, under a purpose of its own, so neither kind of link passes as the other. A change of the security stamp (a password reset, signing out of every device, revoking the `Admin` role) spends links sent before. `confirm-email` answers `204` again for a link used already, and `400` with `Account.InvalidConfirmationToken` for a link that is malformed, expired, spent or meant for another account.
- `resend-confirmation` sends the e-mail while the request waits, like `forgot-password`, and answers `202` whether the address has an unconfirmed account, a confirmed one or none; a malformed address gets `400`. Its timing may tell that an unconfirmed account exists, as with `forgot-password`.
- Limits per client IP: `Identity:RateLimiting:ConfirmEmail` (20 requests per 10 minutes) and `Identity:RateLimiting:ResendConfirmation` (10 per 15 minutes), then `429` with `Retry-After`.
- To require confirmation locally, set `Identity__Accounts__EmailConfirmation__Required=true` on `identity-api`. The frontend page must keep the token private as described under [E-mail](#e-mail).

#### Administrators

The `Admin` role is never granted or revoked over HTTP. The administrator CLI (`Sporeo.Identity.AdminCli`) runs one command and exits with `0` on success (also when nothing had to change) or `1` otherwise. It takes the command only from its arguments and asks for nothing, so it runs from Aspire, scripts and `docker compose run` alike; without a command, or with an invalid one, it prints the usage and exits with `1`:

```bash
# Create an administrator account without a password and e-mail it the link that sets one.
--create-admin <email> [--display-name <name>]   # display name defaults to "Administrator"
# Grant the Admin role to an account that already exists.
--grant-admin <email>
# Revoke the Admin role and end all sessions of the account; it stays as an ordinary User account.
--revoke-admin <email>
```

- `--create-admin` creates the account with the `Admin` and `User` roles and a confirmed address, and fails without changes when the address already has an account. Its password is known only to its owner: the e-mail carries a password reset link (the `reset-password` page, valid as long as `Identity:Accounts:PasswordReset:TokenLifespan`); once it expires, the owner asks for a new one with `forgot-password`. When the e-mail cannot be delivered the account still exists and the command exits with `1`. The registration event waits in `identity.outbox_message` until `identity-api` delivers it, which creates the profile.
- `--grant-admin` keeps the password and the sessions: the role reaches the tokens of `sporeo-web` on their next refresh, at most 10 minutes later. Tokens of `sporeo-mobile` never carry it.
- `--revoke-admin` ends every session of the account at once (access tokens already issued stay valid until they expire). It refuses to revoke the role of the last administrator (`Account.LastAdministrator`); the count and the removal share a serializable transaction, so two revocations at the same time cannot leave none. Account deletion follows the same rule.
- Every command writes one audit entry at the `Warning` level (category `Sporeo.Identity.AdminCli`) with the command, the user id, the outcome and the operating system user that ran it. Neither the log nor the output names the e-mail address, since the output of a container ends up in its logs.
- The CLI validates the configuration before it changes anything and needs the database migrated by `identity-migrator`. It neither migrates nor seeds, so it runs under a database user without DDL rights (on PostgreSQL a LOGIN role with `SELECT`, `INSERT`, `UPDATE` and `DELETE` on the tables and `USAGE` on the sequences of the `identity` and `profile` schemas is enough; `AdminCliTests` runs every command as such a role). It never starts the bus, so RabbitMQ only has to be configured, not running.
- Administrators follow the same password rules as every account for now; a stronger rule for them, which `--grant-admin` would enforce by asking for a new password, is planned after the MVP.

Locally, start the `identity-admin-cli` resource from the dashboard. It runs `--<identity-admin-cli-command> <identity-admin-cli-email>` (by default `--grant-admin admin@sporeo.local`) against the local database, with the e-mails going to MailPit. Change the parameters in the AppHost user secrets and restart the AppHost:

```bash
dotnet user-secrets set Parameters:identity-admin-cli-command create-admin --project src/Platform/Sporeo.AppHost
dotnet user-secrets set Parameters:identity-admin-cli-email ops@sporeo.local --project src/Platform/Sporeo.AppHost
```

Outside Aspire, run the CLI project or its image with the command as arguments. It needs `ConnectionStrings:identity-db` (preferably of the user without DDL rights), `ConnectionStrings:rabbitmq` (the same as `identity-api`), `Email:Smtp:Host` and the other SMTP settings of the environment, `Identity:Frontend:BaseUrl` and, outside Development, `Identity:Tokens:Certificates:Encryption:*` for the Data Protection keys of the link. Everything else has defaults in code:

```bash
dotnet run --project src/Modules/Identity/Sporeo.Identity.AdminCli -- --create-admin ops@sporeo.app
docker run --rm --env-file identity-admin-cli.env <identity-admin-cli-image> --create-admin ops@sporeo.app
```

Keep one break-glass administrator account whose credentials live only in the password manager or vault of the team, so the platform stays administrable when the other administrators lose access.

#### Account deletion

```bash
# Delete the account of the signed-in user for good, confirmed with its current password; answers 204.
curl -X POST http://localhost:5026/api/v1/me/deletion -H "Authorization: Bearer <access_token>"   -H "Content-Type: application/json" -d '{"password":"Player123"}'
```

- Users delete only their own account (GDPR art. 17, App Store 5.1.1(v), Google Play), at once and for good: no grace period and no soft delete. The address can sign up again later as a new account with a new id. `POST` rather than `DELETE /me`, because some proxies and HTTP clients drop the body of a `DELETE`.
- The password protects the account from someone holding a stolen access token: a wrong one answers `400` (`Account.IncorrectPassword`) and counts towards the same lockout as a failed sign-in; a locked-out account answers `403` (`SignIn.LockedOut`). The last administrator answers `409` (`Account.LastAdministrator`), checked in a serializable transaction like `--revoke-admin`. Without a valid access token the answer is `401`. A repeated request for an account deleted already answers `204` and changes nothing. An account created by `--create-admin` sets its password first.
- One transaction deletes the OpenIddict tokens and authorizations of the account (deleted rather than revoked, as they may hold its claims), the account with its roles, claims and logins, and records `UserDeletedIntegrationEvent(UserId, DeletedAt)` in `identity.outbox_message`. The event carries no personal data; its message id is new, not the account id, which identifies the registration event. After the commit a "your account was deleted" notice goes to the former address; a failed delivery does not undo the deletion.
- The Identity consumer of the event on the `identity-user-deleted` queue deletes the profile; an account without a profile and a redelivered event are no error.
- Limit per client IP: `Identity:RateLimiting:DeleteAccount` (10 requests per 15 minutes), then `429` with `Retry-After`. The limiter runs before authentication, so the lockout is what protects each account.
- **Rule for every service:** a service that keeps data tied to a user id consumes `UserDeletedIntegrationEvent` and deletes that data.
- For the privacy policy: an access token issued before the deletion stays valid until it expires, at most 10 minutes; database backups are cleared with their retention period; `_error` queues must be cleared periodically, since they may hold `UserRegisteredIntegrationEvent` with the e-mail address and display name (e.g. `identity-user-registered_error`).
- Known gap: the two events travel through separate queues, so their order is not guaranteed. When the profile creation waits in a redelivery or in `identity-user-registered_error` while the account is deleted, the late registration event creates an orphaned profile. Accepted for now; the fix, a tombstone of deleted profiles, is in `ISSUES.md`.

#### Profile

```bash
# Read the profile of the signed-in user.
curl http://localhost:5026/api/v1/me/profile -H "Authorization: Bearer <access_token>"

# Change the display name; answers 200 with the changed profile.
curl -X PUT http://localhost:5026/api/v1/me/profile -H "Authorization: Bearer <access_token>"   -H "Content-Type: application/json" -d '{"displayName":"Player One"}'
```

- The profile (`profile.user_profiles`: user id, display name, creation and update time) is created by the Identity consumer of `UserRegisteredIntegrationEvent` on the `identity-user-registered` queue, moments after the account. Until then both endpoints answer `404` (`Profile.NotFound`), so a client that reads the profile right after sign-up retries briefly. Both answer `401` without a valid access token; `PUT` answers `400` with the field at fault for a display name that is not 2–50 characters after trimming.
- The consumer only maps the event to `CreateUserProfileCommand` (Identity Core), which brings the display name within the profile rules: it trims it, shortens one longer than 50 characters and replaces one that is missing or shorter than 2 with `User-` and the first four hexadecimal digits of the user id. The user can change it with `PUT`.
- The consumer is idempotent by the profile key and needs no inbox: a redelivered event changes nothing. A failure to save is retried (`EventBus:Retry`) and then lands in `identity-user-registered_error`. The consumer of `UserDeletedIntegrationEvent` (`identity-user-deleted`) deletes the profile the same way, see [Account deletion](#account-deletion).
- The profile code (`Profiles` folders of Core, Infrastructure and Api) knows the account only by its id and the integration events: no foreign key to `identity.asp_net_users`, no reference to ASP.NET Core Identity, OpenIddict or `IdentityDbContext`. A future users service takes it over as a whole.
- A local `identity` database whose administrator was seeded before the registration event existed has no administrator profile: drop the database (or the `postgres-data` volume) to have it seeded again.

Consumers of integration messages retry failures in memory and then redeliver them through the broker with growing delays (`EventBus:Retry`); a message that still fails is moved to the `_error` queue of its endpoint. Delayed redeliveries require the `rabbitmq_delayed_message_exchange` plugin on the broker. The AppHost uses the `masstransit/rabbitmq` image, which ships it.

Every service uses one standard from BuildingBlocks: `AddBuildingBlocksEventBus<TDbContext>` registers the MassTransit bus outbox on the service's DbContext with the inbox window from `EventBus:Outbox`, and consumers registered with `EventBusOutboxConsumerDefinition<TConsumer, TDbContext>` get the consumer outbox and inbox inside the shared retry policy. Consumers are passed separately, so a host that only publishes, such as a migrator, registers the outbox alone. Each service keeps the message in the same transaction as the change that caused it:

| Service | Outgoing messages | `IEventBus` call |
|---|---|---|
| Fixtures | standard: the domain events go through the bus outbox in the Fixtures database, written in the same save as the aggregate by `fixtures-api`, `fixtures-worker` and `fixtures-migrator` (seeded leagues) and delivered by the API and the Worker; the Worker consumes them with the inbox, except `LeagueMonitoringEnabled` (see below) | inside a domain event consumer, adds the geocoding command to the consumer outbox, in the transaction of the consumption |
| Location | standard: consumer outbox with the inbox that skips redelivered commands (bus outbox registered, unused) | not used; the consumer publishes through its consume context |
| Identity | standard: bus outbox in `identity.outbox_message`, written in the request transaction and delivered by `identity-api`; the profile consumers run without the inbox until the profiles move to a users service | only adds the message to `IdentityDbContext`, which must be saved; `identity-migrator` and `identity-admin-cli` therefore need `ConnectionStrings:rabbitmq` too, but register no consumers |

Fixtures domain events are internal messages, not contracts: `DomainEventOutboxInterceptor` sends each pending event of a saved aggregate to its queue (`FixturesDomainEventQueues`, all prefixed `fixtures-`) with the event id as the message id, and `DomainEventConsumer<TEvent>` in the Worker hands it to the MediatR handlers in `Application`. An event type without a queue fails the save. The queues are sent to rather than published, so an event delivered before the Worker first starts waits in its queue. `LeagueMonitoringEnabled` runs without the inbox and the consumer outbox: its handler calls the external provider and synchronizes in scopes of its own, so a consumer transaction would only stay open across the HTTP calls. Its endpoint takes one league at a time, skips the immediate retries of an unavailable provider and pauses for five minutes after three such failures in a row (`DependencyOutagePauseFilter`, inside the redeliveries, because a kill switch sees only the final fault); after a pause one attempt probes the provider and its failure pauses again at once, so the waiting leagues keep their redeliveries. Saving aggregates with domain events in the scope of a consumer without the outbox fails, since the events would reach the broker before the save.

The bus health check is not part of readiness: `/health` of a service stays healthy while the broker is down, because the outboxes keep the messages and consumers resume when the bus reconnects. The state of the bus is reported by `GET /health/bus` (checks tagged `masstransit`), outside readiness, and by the MassTransit metrics and traces in OpenTelemetry.

### E-mail

The Identity service sends its e-mails (password reset, administrator invitation, account deletion and e-mail confirmation) over SMTP with MailKit, through the `IEmailSender` port of Identity Core. `identity-api` and the administrator CLI do not start without the settings below; the migrator sends no e-mails and does not need them.

- `Email:Smtp:Host` (required), `Port` (default `587`), `Security` (`StartTls` by default, `SslOnConnect` for port 465; `None` is accepted only in Development), `FromAddress` (default `no-reply@sporeo.app`), `FromName` and `Timeout` (default 10 seconds, because some e-mails are sent while a request waits). `User` and `Password` are set together or not at all; the password is a secret.
- `Identity:Frontend:BaseUrl` (required) is the address of the web app: absolute, `https` outside Development, without a query or fragment. The e-mails link to its pages (`ResetPasswordPath`, by default `reset-password`, and `ConfirmEmailPath`, by default `confirm-email`) with the `userId` and `token` query parameters, never to the API.
- The pages that read a token from the link must send `Referrer-Policy: no-referrer`, load no third-party scripts and drop the token from the address (`history.replaceState`) once read, so it does not leak through the `Referer` header or the browser history.
- Locally the AppHost runs MailPit and points `identity-api` at it, with the frontend at `http://localhost:5173`; open the `http` link of the `mailpit` resource in the dashboard to read the e-mails. A published manifest carries neither, so the target environment sets the real SMTP server.
- Logs name the kind of e-mail and the user id only, never the address, the content or a token. A delivery failure throws `EmailDeliveryException`, which leaves out a server reply that may quote the address.
- The delivery test (`SmtpEmailSenderMailPitTests`) sends through a real MailPit server, started in Docker by Testcontainers (`axllent/mailpit`, the version the AppHost runs), and reads the message back through its HTTP API.

### Authentication in resource services

A module API validates the Identity access tokens with `AddBuildingBlocksJwtAuthentication(configuration)` and reads the current user through `IUserContext` after `AddBuildingBlocksUserContext()`; it adds `UseAuthentication()` and then `UseAuthorization()` to its pipeline. The gateway validates the same tokens the same way (see [Gateway](#gateway)).

- `Authentication:Jwt:Authority` (required) is the issuer, the public address of the gateway, the same as `Identity:Tokens:Issuer`. JwtBearer reads the discovery document from it through the gateway, and OpenIddict builds the endpoints of that document, the signing keys (`jwks_uri`) among them, from the issuer, so the resource service must reach the public address of the gateway in every environment; locally both are the `gateway` endpoint of the AppHost. `Authentication:Jwt:RequireHttpsMetadata` defaults to `true` and is turned off only for a plain-HTTP authority in local development.
- `Authentication:Jwt:Audience` defaults to `sporeo-api`; `Authentication:Jwt:ClockSkew` to 1 minute, instead of the JwtBearer default of 5, which is half the lifetime of an access token.
- Only access tokens (`typ` `at+jwt`) are accepted. The claims keep their names (`sub`, `email`, `role`, see `SporeoClaimTypes`): the inbound claim mapping is off.
- Administration endpoints use `.RequireAuthorization(AuthorizationPolicies.Admin)`, which requires the `Admin` role. A module with another scheme, such as the Identity service with its own token validation, registers the policy with `AddBuildingBlocksAuthorization()`.
- `IUserContext.UserId` is the `sub` claim as a `Guid`; reading it on an anonymous request throws, because the endpoint should have required authorization. A module wraps it in its own typed identifier at its boundary, for example `new OrganizerId(userContext.UserId)`.

#### Fixtures API

Every `api/v1/admin/*` endpoint of the Fixtures API requires an access token with the `Admin` role, which only the `sporeo-web` client receives: an administrator signed in through `sporeo-mobile` gets `403`. The public endpoints (`api/v1/sports`, `leagues`, `fixtures`, `venues`) need no token. `401` and `403` answer ProblemDetails, as the OpenAPI document describes them.

When the AppHost runs locally it sets `Authentication:Jwt:Authority` to the `gateway` endpoint and turns `RequireHttpsMetadata` off. A published manifest carries neither, so the target environment sets the public HTTPS address of the gateway; without it the Fixtures API does not start.

```bash
# Sign in as the development administrator through the web client, then call an admin endpoint with the access token.
curl -X POST http://localhost:5026/connect/token \
  -d grant_type=password -d client_id=sporeo-web \
  -d username=admin@sporeo.local -d "password=<identity-admin-password>"
curl http://localhost:5026/api/v1/admin/providers -H "Authorization: Bearer <access_token>"
```

In the API reference of the gateway (`http://localhost:5026/scalar`, document Fixtures), paste the access token into `BearerAuth`.

## Gateway

`src/Platform/Sporeo.Gateway` is the only public entry point of the backend: a YARP reverse proxy without business logic or a database. Locally it listens on `http://localhost:5026`; the services stay reachable on their own ports, but clients go through the gateway. Only the gateway has external endpoints in the AppHost, and only the gateway answers CORS, so a browser cannot call a service directly.

| Prefix | Service | Access |
|---|---|---|
| `/connect/*`, `/.well-known/*`, `/api/v1/auth/*` | `identity-api` | anonymous |
| `/api/v1/me/*` | `identity-api` | signed-in user |
| `/api/v1/locations/*` | `location-api` | anonymous |
| `/api/v1/sports/*`, `/api/v1/leagues/*`, `/api/v1/fixtures/*`, `/api/v1/venues/*` | `fixtures-api` | anonymous |
| `/api/v1/admin/*` | `fixtures-api` | `Admin` policy |
| `/openapi/{identity,fixtures,location}.json` | `/openapi/v1.json` of the service | like `/scalar` (see [API reference](#api-reference)) |

- The routes and clusters live in the `ReverseProxy` section of its `appsettings.json`. Paths are forwarded unchanged. The clusters name Aspire resources (`http://identity-api`), which service discovery resolves from the `services__*` variables the AppHost sets, so the gateway holds no service addresses.
- Routes are explicit: a path that no prefix matches answers `404` with ProblemDetails from the gateway and reaches no service. A new endpoint outside the existing prefixes needs a new route.
- The responses of the services pass through unchanged, OAuth errors of `/connect/*` and empty `401` responses included.
- Each route names its access in `AuthorizationPolicy` (`anonymous`, `default` for a signed-in user, or `Admin`); a new route must declare one, which a test checks. The gateway validates the access tokens with `AddBuildingBlocksJwtAuthentication` and the same `Authentication:Jwt` settings as the resource services (see [Authentication in resource services](#authentication-in-resource-services)), and answers a missing or invalid token with `401` and a missing role with `403`, both ProblemDetails, before the request reaches a service. An invalid token on an anonymous route is ignored, so a client with an expired access token still refreshes it and signs out.
- Defense in depth: the token is forwarded unchanged and the gateway adds no identity headers, so the services still validate it themselves.
- When the AppHost runs locally it sets the `Authentication:Jwt:Authority` of the gateway to its own endpoint, whose `/.well-known/*` route leads to `identity-api`. A published deployment sets the public HTTPS address of the gateway; without it the gateway does not start.
- The gateway has its own `/health`, `/alive` and `/health/bus`; those of the services are not routed (see [Health and observability](#health-and-observability)).

### API reference

The gateway serves one Scalar reference for all the services at `/scalar`, the "API Reference" link of the gateway in the Aspire dashboard. The services serve only their OpenAPI documents (`/openapi/v1.json`, also read by Orval), no Scalar of their own.

- `ApiReference:Documents` lists a document per service: its `Name`, the `Title` Scalar shows and the `ClusterId` of the `ReverseProxy` section. For each one the gateway adds a route `/openapi/{Name}.json` to `/openapi/v1.json` of that cluster, in code (`ApiReferenceExtensions`), so the list of documents and their routes cannot drift apart. A malformed entry, a `ClusterId` the `ReverseProxy` section does not define included, stops the gateway at start.
- `ApiReference:Enabled` exposes the reference and the routes of the documents; when not set, only in Development, like the documents of the services. Otherwise neither exists, so the paths answer the gateway's `404` and reach no service. `ApiReference:RequireAuthorization` asks for a signed-in user, on the reference and on the documents.
- A service shows in the reference only when its own document is exposed too (`ApiDocumentation:Enabled` of the service); otherwise its `404` passes through.
- The documents list the gateway as their server (`ApiDocumentation:Servers` of the services), so "Try it" sends the requests through the gateway and its policies, from the same origin, without CORS. The AppHost sets it to the gateway endpoint when it runs locally; a published deployment sets `ApiDocumentation__Servers__0__Url` of each service to the public address of the gateway.
- `/connect/*` is not in the document of Identity, so sign in with `curl` (see [Authentication in resource services](#authentication-in-resource-services)) and paste the access token into `BearerAuth`.

### CORS and limits

- `Cors:AllowedOrigins` lists the browser origins allowed to call the backend: scheme, host and port only, without a path or a trailing slash (`https://sporeo.app`, not `https://sporeo.app/`). A malformed entry stops the gateway at start. The list is empty by default, so no browser origin is allowed; the AppHost adds the Vite dev server (`http://localhost:5173`) when it runs locally. The policy allows any method and header, no credentials (the clients send bearer tokens, not cookies), and exposes `Retry-After` and `Location`. CORS runs before the authorization, so a preflight to a protected route is answered without a token, and the gateway's own errors carry the CORS headers too. The services have no CORS of their own.
- `Limits:RequestTimeout` (default `00:01:00`) bounds every request, the service's response included; past it the gateway answers `504`. A route that needs longer sets its own `Timeout` in the `ReverseProxy` section, e.g. `"Timeout": "00:02:00"`. Past 100 seconds YARP gives up on a silent service anyway (`HttpRequest.ActivityTimeout` of the cluster), so `Limits:RequestTimeout` above that stops the gateway at start; keep a route's own `Timeout` below it too. Each timeout is logged as a Warning in the `Sporeo.Gateway.Timeouts` category, with the route and the address of the service but without the query; YARP itself takes it for a cancelled request and logs it below the Warning level the gateway keeps for it. The timeouts are off while a debugger is attached.
- `Limits:MaxRequestBodySize` (default 1 MB) bounds the request body. A larger declared `Content-Length` answers `413` before anything is forwarded; a chunked body is cut off with `413` by the server once it passes the limit. The limit applies to Kestrel (containers) and to IIS (App Service on Windows). The header limits stay at the server defaults: 32 KB in total on Kestrel, the http.sys settings on IIS.
- A service that cannot be reached answers `502`, one that answers too late `504`. Like `404`, `401`, `403` and `413`, these errors of the gateway itself are ProblemDetails; a client whose `Accept` excludes JSON gets the status alone (or the plain text of the status code pages outside the proxy) instead of an error `500`.

### Rate limiting

- The gateway limits all the traffic of one client, on top of the limits the services keep for their own endpoints (Identity: the token endpoint, sign-up, password reset, e-mail confirmation and account deletion; Location: the search). It reads no body and knows none of those rules.
- A request with a valid access token counts against its user (the `sub` of the token), so signed-in users behind one address (carrier-grade NAT) do not share a limit; any other request, one with an invalid token included, counts against the client address. Behind a trusted proxy that is the address of its forwarded headers (see [Forwarded headers](#forwarded-headers)). An IPv4 address counts by itself and an IPv6 address by its /64 network, which one client usually holds whole (`ClientAddressKey` in `BuildingBlocks.Api`); the limits of Identity and Location key their clients the same way.
- `RateLimiting:Anonymous` (default 1200 a minute per address) and `RateLimiting:Authenticated` (default 600 a minute per user) are sliding windows of `PermitLimit`, `Window` and `SegmentsPerWindow`, the same shape as the limits of the services (`SlidingWindowLimit` in `BuildingBlocks.Api`). A value out of range stops the gateway at start. Both must stay at least twice the highest limit of a service (today `Identity:RateLimiting:Refresh`, 300 a minute), so the gateway never stops a client before a service would; a test reads the `appsettings.json` of the services and checks it.
- The limit covers every request, unknown paths and the `401` and `403` of the gateway included, and `/connect/revoke`, which has no limit in Identity. `/health` and `/alive` are not limited. A preflight is answered by CORS first and uses up no permit.
- Over the limit the gateway answers `429` with ProblemDetails, the CORS headers and `Retry-After` (one segment of the window), before anything is forwarded. The rejections show in the `aspnetcore.rate_limiting.requests` metric; they are not logged one by one.
- The token is validated before the limiter, which needs its `sub`, so a request over the limit still costs the check of its signature. That is accepted for the MVP; should it matter, a cheap, high limit per address before the authentication would cap it.
- The counters live in memory, which holds for a single gateway instance; a shared limiter in Redis is a backlog item.

### Health and observability

- Each cluster checks its service with `GET /health` every 15 seconds; a probe times out after 10 seconds, and 2 failures in a row take the service out until a probe succeeds again. A cluster left without a healthy destination answers `503` with ProblemDetails at once (`AvailableDestinationsPolicy: HealthyAndUnknown`) instead of waiting for a connection error or the timeout. A stopped service is out within about 30 seconds and back within 15 seconds of its start. Each cluster sets this in its `HealthCheck` section, which a test checks for every cluster.
- No passive health check: each cluster has one destination, so taking it out on the failures of forwarded requests would keep a service out for a fixed period after it is back, which a successful probe cannot undo. Errors `5xx` of a service do not take it out either: they may be errors of its domain.
- `/health` of a service does not depend on the broker, and its checks of external providers (Nominatim) report `Degraded` (still `200`), time out after 5 seconds and reuse their result for 60 seconds. The probe waits longer than those checks, so a broker or provider outage does not take the service out, and the probes add no traffic to those APIs.
- The AppHost starts the gateway once every API answers its `/health`, so its first probes do not hit services still starting.
- A `503` for every path of one service means the gateway took it out. Its log says why: `Probing destination … failed` with the cause (a `TaskCanceledException` is a probe that timed out), then `Active health state of destination … is set to 'Unhealthy'`. A service stopped at a breakpoint for longer than two probes is taken out the same way, until the next probe after it resumes.
- `/health` of the gateway calls no service: it reads the destinations the checks left (`ClusterAvailabilityHealthCheck`) and is `Degraded`, still `200`, while a cluster has none, so a service down never restarts the gateway, and the probes of the orchestrator, which are not rate limited, make no traffic behind it. The response carries the status only.
- Every trace starts in the gateway: the `traceparent`, `tracestate` and `baggage` of a client are ignored (`UntrustedTraceContextPropagator`, and the trace context propagator for OpenTelemetry), and each forwarded request carries the gateway's own context, so a request shows as one trace in the Aspire dashboard, from the gateway through its HTTP call to the service.
- The id of that trace is the correlation id. Every response, the gateway's own errors included, returns it in `X-Correlation-ID` (exposed to the browser by CORS), and the ProblemDetails of the gateway carry it in `traceId` too. An `X-Correlation-ID` sent by a client replaces nothing and is not forwarded; a well-formed one (up to 64 characters of letters, digits, `.`, `_`, `:` and `-`) is kept on the gateway's span (`sporeo.client_correlation_id`) and in the scope of its logs.
- The gateway logs one line per request (category `Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware`): the method, the path, the status and the duration, with the trace id from the scope; never the query, the headers or the body. The probes of `/health` and `/alive` are neither logged nor traced, and the active health checks of the gateway are not traced as HTTP calls either.

### Forwarded headers

The gateway forwards `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host` to the services, replacing whatever the client sent. The Identity and Location APIs and the gateway itself accept `X-Forwarded-For` and `X-Forwarded-Proto` only from the proxies listed in `ForwardedHeaders:KnownProxies` (addresses) and `ForwardedHeaders:KnownNetworks` (CIDR), through `AddBuildingBlocksForwardedHeaders` and `UseForwardedHeaders`, first in the pipeline. Nothing is trusted by default, not even loopback, and `X-Forwarded-Host` is ignored.

- The Identity and Location APIs list the address or network of the gateway. Their rate limits then count the real client, and OpenIddict outside Development accepts requests that reached the gateway over HTTPS. Locally the AppHost lists loopback (`127.0.0.0/8`, `::1/128`) for both.
- The gateway lists the TLS terminator in front of it (load balancer, App Service front end), if there is one. It then forwards the original client address and `https` to the services.
- A wrong entry stops the host at start.

The resource services read discovery and the signing keys from the public address of the gateway (`Authentication:Jwt:Authority` = issuer), so on every environment they must reach that address. An internal metadata address would keep this traffic inside the network, but the discovery document lists the keys under the issuer anyway; that change waits until the services run in a network without outbound access.

## Admin catalog

TheSportsDB sits behind Cloudflare, which limits requests per IP address regardless of the key, so only `fixtures-worker` calls it: the client, the key, the rate limiter (`ExternalProviders:TheSportsDb:RequestsPerMinute`) and the `thesportsdb` health check are registered there alone. The Fixtures API gets no key.

- `CatalogRefreshJob` (Quartz, `Worker:CatalogRefreshCron`, by default every 12 hours) fetches the sports and leagues and caches them in Redis (`fixtures:catalog:{provider}:*`) without expiration. A failed refresh keeps the last catalog. On start the worker fires the job once and it skips if the catalog is already cached.
- `GET api/v1/admin/catalogs` only reads that cache. Until the worker has filled it, it answers `503` with `Catalog.Unavailable` and `Retry-After: 60`.
- `POST api/v1/admin/catalogs/refresh` answers `202` and sends `CatalogRefreshRequestedMessage` through the outbox to `fixtures-catalog-refresh-requested`; the worker fires the job, which ignores a request within 5 minutes of the last call to TheSportsDB, failed or not, so repeated requests during an outage do not spend the request budget the fixture sync shares.
- The job reports `fixtures.catalog.refreshes.completed`, `.skipped` and `.failed`, tagged with `mode` (`Scheduled`, `IfEmpty`, `Manual`), apart from the fixture sync metrics.
- The rate limiter lives in the memory of one worker. With several workers calling TheSportsDB in parallel it would need to move to Redis.

## Health endpoints

- `GET /alive` — liveness (self check)
- `GET /health` — readiness (includes the Nominatim check when Location Infrastructure is registered; each upstream check reuses its last result for 60 seconds, so frequent probes do not add traffic to the rate-limited APIs). The Fixtures API has no TheSportsDB check: only the Fixtures worker, which has no HTTP endpoints, registers the integration and its `thesportsdb` check. That check requests `all_sports.php` with the configured key, so `Degraded` means that TheSportsDB is down or rejects the key (`403`). The old test key `3` no longer works; use `123` or a premium key.
- `GET /health/bus` — connection to the message broker, outside readiness; a service without a bus reports healthy

The gateway probes `/health` of each service; its own `/health` reports the clusters without an available destination (see [Health and observability](#health-and-observability)).

## Docker

See Dockerfiles under `src/Platform/Sporeo.Gateway`, `src/Modules/Fixtures/Sporeo.Fixtures.Api`, `src/Modules/Fixtures/Sporeo.Fixtures.Worker`, `src/Modules/Fixtures/Sporeo.Fixtures.Migrator`, `src/Modules/Location/Sporeo.Location.Api`, `src/Modules/Location/Sporeo.Location.Migrator`, `src/Modules/Identity/Sporeo.Identity.Api`, `src/Modules/Identity/Sporeo.Identity.Migrator` and `src/Modules/Identity/Sporeo.Identity.AdminCli`. Build them from the `backend` directory. The migrators run once before each deployment and exit; the CLI runs on demand.
