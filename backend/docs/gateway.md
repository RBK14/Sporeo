# Gateway

[Backend README](../README.md)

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
- Each route names its access in `AuthorizationPolicy` (`anonymous`, `default` for a signed-in user, or `Admin`); a new route must declare one, which a test checks. The gateway validates the access tokens with `AddBuildingBlocksJwtAuthentication` and the same `Authentication:Jwt` settings as the resource services (see [Authentication in resource services](authentication.md)), and answers a missing or invalid token with `401` and a missing role with `403`, both ProblemDetails, before the request reaches a service. An invalid token on an anonymous route is ignored, so a client with an expired access token still refreshes it and signs out.
- Defense in depth: the token is forwarded unchanged and the gateway adds no identity headers, so the services still validate it themselves.
- When the AppHost runs locally it sets the `Authentication:Jwt:Authority` of the gateway to its own endpoint, whose `/.well-known/*` route leads to `identity-api`. A published deployment sets the public HTTPS address of the gateway; without it the gateway does not start.
- The gateway has its own `/health`, `/alive` and `/health/bus`; those of the services are not routed (see [Health and observability](#health-and-observability)).

## API reference

The gateway serves one Scalar reference for all the services at `/scalar`, the "API Reference" link of the gateway in the Aspire dashboard. The services serve only their OpenAPI documents (`/openapi/v1.json`, also read by Orval), no Scalar of their own.

- `ApiReference:Documents` lists a document per service: its `Name`, the `Title` Scalar shows and the `ClusterId` of the `ReverseProxy` section. For each one the gateway adds a route `/openapi/{Name}.json` to `/openapi/v1.json` of that cluster, in code (`ApiReferenceExtensions`), so the list of documents and their routes cannot drift apart. A malformed entry, a `ClusterId` the `ReverseProxy` section does not define included, stops the gateway at start.
- `ApiReference:Enabled` exposes the reference and the routes of the documents; when not set, only in Development, like the documents of the services. Otherwise neither exists, so the paths answer the gateway's `404` and reach no service. `ApiReference:RequireAuthorization` asks for a signed-in user, on the reference and on the documents.
- A service shows in the reference only when its own document is exposed too (`ApiDocumentation:Enabled` of the service); otherwise its `404` passes through.
- The documents list the gateway as their server (`ApiDocumentation:Servers` of the services), so "Try it" sends the requests through the gateway and its policies, from the same origin, without CORS. The AppHost sets it to the gateway endpoint when it runs locally; a published deployment sets `ApiDocumentation__Servers__0__Url` of each service to the public address of the gateway.
- `/connect/*` is not in the document of Identity, so sign in with `curl` (see [Authentication in resource services](authentication.md)) and paste the access token into `BearerAuth`.

## CORS and limits

- `Cors:AllowedOrigins` lists the browser origins allowed to call the backend: scheme, host and port only, without a path or a trailing slash (`https://sporeo.app`, not `https://sporeo.app/`). A malformed entry stops the gateway at start. The list is empty by default, so no browser origin is allowed; the AppHost adds the Vite dev server (`http://localhost:5173`) when it runs locally. The policy allows any method and header, no credentials (the clients send bearer tokens, not cookies), and exposes `Retry-After` and `Location`. CORS runs before the authorization, so a preflight to a protected route is answered without a token, and the gateway's own errors carry the CORS headers too. The services have no CORS of their own.
- `Limits:RequestTimeout` (default `00:01:00`) bounds every request, the service's response included; past it the gateway answers `504`. A route that needs longer sets its own `Timeout` in the `ReverseProxy` section, e.g. `"Timeout": "00:02:00"`. Past 100 seconds YARP gives up on a silent service anyway (`HttpRequest.ActivityTimeout` of the cluster), so `Limits:RequestTimeout` above that stops the gateway at start; keep a route's own `Timeout` below it too. Each timeout is logged as a Warning in the `Sporeo.Gateway.Timeouts` category, with the route and the address of the service but without the query; YARP itself takes it for a cancelled request and logs it below the Warning level the gateway keeps for it. The timeouts are off while a debugger is attached.
- `Limits:MaxRequestBodySize` (default 1 MB) bounds the request body. A larger declared `Content-Length` answers `413` before anything is forwarded; a chunked body is cut off with `413` by the server once it passes the limit. The limit applies to Kestrel (containers) and to IIS (App Service on Windows). The header limits stay at the server defaults: 32 KB in total on Kestrel, the http.sys settings on IIS.
- A service that cannot be reached answers `502`, one that answers too late `504`. Like `404`, `401`, `403` and `413`, these errors of the gateway itself are ProblemDetails; a client whose `Accept` excludes JSON gets the status alone (or the plain text of the status code pages outside the proxy) instead of an error `500`.

## Rate limiting

- The gateway limits all the traffic of one client, on top of the limits the services keep for their own endpoints (Identity: the token endpoint, sign-up, password reset, e-mail confirmation and account deletion; Location: the search). It reads no body and knows none of those rules.
- A request with a valid access token counts against its user (the `sub` of the token), so signed-in users behind one address (carrier-grade NAT) do not share a limit; any other request, one with an invalid token included, counts against the client address. Behind a trusted proxy that is the address of its forwarded headers (see [Forwarded headers](#forwarded-headers)). An IPv4 address counts by itself and an IPv6 address by its /64 network, which one client usually holds whole (`ClientAddressKey` in `BuildingBlocks.Api`); the limits of Identity and Location key their clients the same way.
- `RateLimiting:Anonymous` (default 1200 a minute per address) and `RateLimiting:Authenticated` (default 600 a minute per user) are sliding windows of `PermitLimit`, `Window` and `SegmentsPerWindow`, the same shape as the limits of the services (`SlidingWindowLimit` in `BuildingBlocks.Api`). A value out of range stops the gateway at start. Both must stay at least twice the highest limit of a service (today `Identity:RateLimiting:Refresh`, 300 a minute), so the gateway never stops a client before a service would; a test reads the `appsettings.json` of the services and checks it.
- The limit covers every request, unknown paths and the `401` and `403` of the gateway included, and `/connect/revoke`, which has no limit in Identity. `/health` and `/alive` are not limited. A preflight is answered by CORS first and uses up no permit.
- Over the limit the gateway answers `429` with ProblemDetails, the CORS headers and `Retry-After` (one segment of the window), before anything is forwarded. The rejections show in the `aspnetcore.rate_limiting.requests` metric; they are not logged one by one.
- The token is validated before the limiter, which needs its `sub`, so a request over the limit still costs the check of its signature. That is accepted for the MVP; should it matter, a cheap, high limit per address before the authentication would cap it.
- The counters live in memory, which holds for a single gateway instance; a shared limiter in Redis is a backlog item.

## Health and observability

- Each cluster checks its service with `GET /health` every 15 seconds; a probe times out after 10 seconds, and 2 failures in a row take the service out until a probe succeeds again. A cluster left without a healthy destination answers `503` with ProblemDetails at once (`AvailableDestinationsPolicy: HealthyAndUnknown`) instead of waiting for a connection error or the timeout. A stopped service is out within about 30 seconds and back within 15 seconds of its start. Each cluster sets this in its `HealthCheck` section, which a test checks for every cluster.
- No passive health check: each cluster has one destination, so taking it out on the failures of forwarded requests would keep a service out for a fixed period after it is back, which a successful probe cannot undo. Errors `5xx` of a service do not take it out either: they may be errors of its domain.
- `/health` of a service does not depend on the broker, and its checks of external providers (Nominatim) report `Degraded` (still `200`), time out after 5 seconds and reuse their result for 60 seconds. The probe waits longer than those checks, so a broker or provider outage does not take the service out, and the probes add no traffic to those APIs.
- The AppHost starts the gateway once every API answers its `/health`, so its first probes do not hit services still starting.
- A `503` for every path of one service means the gateway took it out. Its log says why: `Probing destination … failed` with the cause (a `TaskCanceledException` is a probe that timed out), then `Active health state of destination … is set to 'Unhealthy'`. A service stopped at a breakpoint for longer than two probes is taken out the same way, until the next probe after it resumes.
- `/health` of the gateway calls no service: it reads the destinations the checks left (`ClusterAvailabilityHealthCheck`) and is `Degraded`, still `200`, while a cluster has none, so a service down never restarts the gateway, and the probes of the orchestrator, which are not rate limited, make no traffic behind it. The response carries the status only.
- Every trace starts in the gateway: the `traceparent`, `tracestate` and `baggage` of a client are ignored (`UntrustedTraceContextPropagator`, and the trace context propagator for OpenTelemetry), and each forwarded request carries the gateway's own context, so a request shows as one trace in the Aspire dashboard, from the gateway through its HTTP call to the service.
- The id of that trace is the correlation id. Every response, the gateway's own errors included, returns it in `X-Correlation-ID` (exposed to the browser by CORS), and the ProblemDetails of the gateway carry it in `traceId` too. An `X-Correlation-ID` sent by a client replaces nothing and is not forwarded; a well-formed one (up to 64 characters of letters, digits, `.`, `_`, `:` and `-`) is kept on the gateway's span (`sporeo.client_correlation_id`) and in the scope of its logs.
- The gateway logs one line per request (category `Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware`): the method, the path, the status and the duration, with the trace id from the scope; never the query, the headers or the body. The probes of `/health` and `/alive` are neither logged nor traced, and the active health checks of the gateway are not traced as HTTP calls either.

## Forwarded headers

The gateway forwards `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host` to the services, replacing whatever the client sent. The Identity and Location APIs and the gateway itself accept `X-Forwarded-For` and `X-Forwarded-Proto` only from the proxies listed in `ForwardedHeaders:KnownProxies` (addresses) and `ForwardedHeaders:KnownNetworks` (CIDR), through `AddBuildingBlocksForwardedHeaders` and `UseForwardedHeaders`, first in the pipeline. Nothing is trusted by default, not even loopback, and `X-Forwarded-Host` is ignored.

- The Identity and Location APIs list the address or network of the gateway. Their rate limits then count the real client, and OpenIddict outside Development accepts requests that reached the gateway over HTTPS. Locally the AppHost lists loopback (`127.0.0.0/8`, `::1/128`) for both.
- The gateway lists the TLS terminator in front of it (load balancer, App Service front end), if there is one. It then forwards the original client address and `https` to the services.
- A wrong entry stops the host at start.

The resource services read discovery and the signing keys from the public address of the gateway (`Authentication:Jwt:Authority` = issuer), so on every environment they must reach that address. An internal metadata address would keep this traffic inside the network, but the discovery document lists the keys under the issuer anyway; that change waits until the services run in a network without outbound access.
