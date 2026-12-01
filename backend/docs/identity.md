# Identity

[Backend README](../README.md). Commands run from the `backend` directory.

## Accounts and roles

The Identity migrator always seeds the `Admin` and `User` roles. The administrator account (`Identity:Seed`, display name `Identity:Seed:AdminDisplayName`, by default `Administrator`) is seeded only when the AppHost runs locally; an existing account is never changed, so its password and roles survive later migrations. The migrator refuses to run with `Identity:Seed:Enabled` outside Development: on other environments the first administrator is created with the [administrator CLI](#administrators). Failed sign-ins lock an account for 15 minutes after 5 attempts (`Identity:Accounts:Lockout`).

## Identity tokens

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
- Development uses the OpenIddict development certificates and allows plain HTTP. Other environments need a signing and an encryption certificate, shared by all instances, as base64 PFX files with their passwords (secrets): `Identity__Tokens__Certificates__Signing__Base64`, `..__Signing__Password`, `..__Encryption__Base64`, `..__Encryption__Password`. Behind the gateway TLS ends before the service, so OpenIddict accepts a request only when `X-Forwarded-Proto: https` comes from a trusted proxy (see [Forwarded headers](gateway.md#forwarded-headers)); otherwise it answers `invalid_request` (ID2083).
- `/connect/token` is limited per client IP (behind the gateway, the address from its forwarded headers) and answers `429` with `Retry-After` above the limit. Sign-ins (`Identity:RateLimiting:Password`, by default 10 requests per minute) and refreshes (`Identity:RateLimiting:Refresh`, by default 300 per minute) are counted apart: behind carrier-grade NAT many users share one address and each refreshes every few minutes, so a sign-in limit would end their sessions.

## Signing out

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

## Registration

```bash
# Create an account; answers 201 with {"userId": "..."} and no tokens. Sign in through /connect/token afterwards.
curl -X POST http://localhost:5026/api/v1/auth/register -H "Content-Type: application/json" \
  -d '{"email":"player@sporeo.local","password":"Player123","displayName":"Player"}'
```

- Sign-up always grants the `User` role; the request has no role field, and an over-posted one is ignored. The display name is trimmed and must be 2–50 characters; the password follows `Identity:Accounts:Password`. Errors are ProblemDetails: `400` with the fields at fault, `409` (`Account.EmailTaken`) for an address that already has an account.
- `409` tells that an account exists for the address. That is accepted for the MVP; the rate limit makes probing and bulk account creation slow: `Identity:RateLimiting:Register`, by default 20 sign-ups per 10 minutes per client IP, then `429` with `Retry-After`. The limit is not lower because behind carrier-grade NAT many people share one address; a CAPTCHA or a global limit is planned after the MVP.
- Every created account (sign-up, the development seed and later the administrator CLI) publishes `UserRegisteredIntegrationEvent` (`Sporeo.Identity.Messaging.Contracts`) through the MassTransit outbox in `identity.outbox_message`, in the same transaction as the account; its message id is the account id. The event carries the e-mail address and the display name, so `_error` queues holding it must be cleared periodically. The migrator records the seeded administrator's event without starting the bus (it needs only `ConnectionStrings:rabbitmq`, the same as `identity-api`, because the outbox stores addresses built from it); `identity-api` delivers it once it runs. A local `Identity` database seeded before this change has an administrator without that event: drop the database (or the `postgres-data` volume) to have it seeded again.

## Password reset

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

## E-mail confirmation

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

## Administrators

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

## Account deletion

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
- Known gap: the two events travel through separate queues, so their order is not guaranteed. When the profile creation waits in a redelivery or in `identity-user-registered_error` while the account is deleted, the late registration event creates an orphaned profile. Accepted for now; the fix is a tombstone of deleted profiles.

## Profile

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

## E-mail

The Identity service sends its e-mails (password reset, administrator invitation, account deletion and e-mail confirmation) over SMTP with MailKit, through the `IEmailSender` port of Identity Core. `identity-api` and the administrator CLI do not start without the settings below; the migrator sends no e-mails and does not need them.

- `Email:Smtp:Host` (required), `Port` (default `587`), `Security` (`StartTls` by default, `SslOnConnect` for port 465; `None` is accepted only in Development), `FromAddress` (default `no-reply@sporeo.app`), `FromName` and `Timeout` (default 10 seconds, because some e-mails are sent while a request waits). `User` and `Password` are set together or not at all; the password is a secret.
- `Identity:Frontend:BaseUrl` (required) is the address of the web app: absolute, `https` outside Development, without a query or fragment. The e-mails link to its pages (`ResetPasswordPath`, by default `reset-password`, and `ConfirmEmailPath`, by default `confirm-email`) with the `userId` and `token` query parameters, never to the API.
- The pages that read a token from the link must send `Referrer-Policy: no-referrer`, load no third-party scripts and drop the token from the address (`history.replaceState`) once read, so it does not leak through the `Referer` header or the browser history.
- Locally the AppHost runs MailPit and points `identity-api` at it, with the frontend at `http://localhost:5173`; open the `http` link of the `mailpit` resource in the dashboard to read the e-mails. A published manifest carries neither, so the target environment sets the real SMTP server.
- Logs name the kind of e-mail and the user id only, never the address, the content or a token. A delivery failure throws `EmailDeliveryException`, which leaves out a server reply that may quote the address.
- The delivery test (`SmtpEmailSenderMailPitTests`) sends through a real MailPit server, started in Docker by Testcontainers (`axllent/mailpit`, the version the AppHost runs), and reads the message back through its HTTP API.
