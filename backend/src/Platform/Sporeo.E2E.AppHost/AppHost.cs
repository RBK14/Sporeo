var builder = DistributedApplication.CreateBuilder(args);

// Fixed ports, all different from the development environment, so both can run at the same time and the tests know
// every address in advance. The web app is the Vite dev server of web-admin started in its "e2e" mode.
const int GatewayPort = 5126;
const int StubsPort = 5190;
const int MailPitPort = 5191;
const string WebOrigin = "http://localhost:5183";

// No volumes: every start of the environment begins with empty databases, filled only by the migrators and the sync.
var sporeo = builder.AddSporeo(new SporeoTopologyOptions(PersistData: false, WebOrigin, MailPitPort));

// The external providers answer from recorded responses (backend/tests/E2E/Stubs). The worker and location-api run
// on the host and reach the stubs on loopback, the only place where a provider may be called over plain HTTP.
var stubsDirectory = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "..", "..", "tests", "E2E", "Stubs"));

var stubs = builder.AddContainer("provider-stubs", "wiremock/wiremock", "3.13.2-alpine")
    .WithBindMount(stubsDirectory, "/home/wiremock", isReadOnly: true)
    // Templating fills the dates of the fixtures relative to the moment of the request.
    .WithArgs("--global-response-templating", "--disable-banner")
    .WithHttpEndpoint(port: StubsPort, targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/__admin/health");

var stubsEndpoint = stubs.GetEndpoint("http");

sporeo.FixturesWorker
    .WithEnvironment("ExternalProviders__TheSportsDb__BaseUrl", ReferenceExpression.Create($"{stubsEndpoint}/thesportsdb/api/v1/json/"))
    // The stubs have no request limit, so the sync is not slowed down to the free-key pace.
    .WithEnvironment("ExternalProviders__TheSportsDb__RequestsPerMinute", "1000")
    .WaitFor(stubs);

sporeo.LocationApi
    .WithEnvironment("Geocoding__Nominatim__BaseUrl", ReferenceExpression.Create($"{stubsEndpoint}/nominatim"))
    .WithEnvironment("Geocoding__Google__BaseUrl", ReferenceExpression.Create($"{stubsEndpoint}/google/maps/api/"))
    .WithEnvironment("Search__Google__BaseUrl", ReferenceExpression.Create($"{stubsEndpoint}/google/places/v1/"))
    .WaitFor(stubs);

// Every test signs in on its own and all the requests come from one address, so the per-client limits of the account
// endpoints would stop the run after a few tests. The lockout after failed sign-ins is a separate mechanism and stays.
foreach (var policy in new[] { "Password", "Register", "ForgotPassword", "ResetPassword", "ConfirmEmail", "ResendConfirmation" })
{
    sporeo.IdentityApi.WithEnvironment($"Identity__RateLimiting__{policy}__PermitLimit", "1000");
}

sporeo.Gateway.WithEndpoint("http", endpoint => endpoint.Port = GatewayPort);

// The services stay internal, but their launch profiles fix the ports of the development environment.
sporeo.IdentityApi.WithEndpoint("http", endpoint => endpoint.Port = 5156);
sporeo.FixturesApi.WithEndpoint("http", endpoint => endpoint.Port = 5136);
sporeo.LocationApi.WithEndpoint("http", endpoint => endpoint.Port = 5146);

builder.Build().Run();
