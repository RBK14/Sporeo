# Authentication in resource services

[Backend README](../README.md)

A module API validates the Identity access tokens with `AddBuildingBlocksJwtAuthentication(configuration)` and reads the current user through `IUserContext` after `AddBuildingBlocksUserContext()`; it adds `UseAuthentication()` and then `UseAuthorization()` to its pipeline. The gateway validates the same tokens the same way (see [Gateway](gateway.md)).

- `Authentication:Jwt:Authority` (required) is the issuer, the public address of the gateway, the same as `Identity:Tokens:Issuer`. JwtBearer reads the discovery document from it through the gateway, and OpenIddict builds the endpoints of that document, the signing keys (`jwks_uri`) among them, from the issuer, so the resource service must reach the public address of the gateway in every environment; locally both are the `gateway` endpoint of the AppHost. `Authentication:Jwt:RequireHttpsMetadata` defaults to `true` and is turned off only for a plain-HTTP authority in local development.
- `Authentication:Jwt:Audience` defaults to `sporeo-api`; `Authentication:Jwt:ClockSkew` to 1 minute, instead of the JwtBearer default of 5, which is half the lifetime of an access token.
- Only access tokens (`typ` `at+jwt`) are accepted. The claims keep their names (`sub`, `email`, `role`, see `SporeoClaimTypes`): the inbound claim mapping is off.
- Administration endpoints use `.RequireAuthorization(AuthorizationPolicies.Admin)`, which requires the `Admin` role. A module with another scheme, such as the Identity service with its own token validation, registers the policy with `AddBuildingBlocksAuthorization()`.
- `IUserContext.UserId` is the `sub` claim as a `Guid`; reading it on an anonymous request throws, because the endpoint should have required authorization. A module wraps it in its own typed identifier at its boundary, for example `new OrganizerId(userContext.UserId)`.

## Fixtures API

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
