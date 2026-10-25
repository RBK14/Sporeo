using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Proxies;
using Sporeo.Gateway.Cors;
using Sporeo.Gateway.Limits;
using Sporeo.Gateway.Proxy;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddProblemDetails();
builder.Services.AddBuildingBlocksForwardedHeaders(builder.Configuration);

// Browsers reach only the gateway, so it alone answers CORS, for the origins of the Cors section.
builder.Services.AddGatewayCors(builder.Configuration);
builder.Services.AddRequestLimits(builder.Configuration);

// The gateway validates the access tokens like the services do and rejects the requests a route's policy refuses
// before they reach a service. The services still validate the token themselves: it is forwarded unchanged, and the
// gateway adds no identity headers.
builder.Services.AddBuildingBlocksJwtAuthentication(builder.Configuration);

// The routes and clusters live in the ReverseProxy section. The clusters name Aspire resources (http://identity-api),
// which service discovery resolves, so the gateway holds no service addresses.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

var app = builder.Build();

// First: with a TLS terminator in front, the client address and https come from its headers. YARP forwards both
// to the services in X-Forwarded-For and X-Forwarded-Proto, replacing whatever the client sent.
app.UseForwardedHeaders();

app.UseExceptionHandler();

// Errors of the gateway itself, such as the 404 of a path no route matches or the 401 and 403 of the authorization
// below, answer ProblemDetails like the services.
app.UseStatusCodePages();

// Before the authorization: a preflight carries no token, so it is answered here, also on the protected routes.
// The gateway's own errors get the CORS headers too, so a browser can read their ProblemDetails.
app.UseCors(GatewayCorsExtensions.PolicyName);

// A body over the limit is refused before anything is forwarded; the timeout covers the service's response.
app.UseRequestLimits();

// Each route names its policy in the ReverseProxy section (anonymous, default or Admin). The challenge and the
// forbidden response come before the proxy pipeline, which turns the status code pages off only for the services.
app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();

app.MapReverseProxy(proxy =>
{
    proxy.UseServiceResponsesAsIs();
    proxy.UseForwarderErrorProblemDetails();

    // A custom proxy pipeline replaces the default one, so its steps are added back.
    proxy.UseSessionAffinity();
    proxy.UseLoadBalancing();
    proxy.UsePassiveHealthChecks();
});

await app.RunAsync();

public partial class Program;
