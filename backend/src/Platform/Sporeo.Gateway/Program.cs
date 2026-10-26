using OpenTelemetry;
using OpenTelemetry.Context.Propagation;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Api.Proxies;
using Sporeo.Gateway.ApiReference;
using Sporeo.Gateway.Cors;
using Sporeo.Gateway.Errors;
using Sporeo.Gateway.Health;
using Sporeo.Gateway.Limits;
using Sporeo.Gateway.Observability;
using Sporeo.Gateway.Proxy;
using Sporeo.Gateway.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// For the whole process: the ASP.NET Core instrumentation of OpenTelemetry extracts the incoming context once more with
// its own default propagator, trace context and baggage, and starts a child of the client's trace when it differs. It
// leaves the extraction to ASP.NET Core, whose propagator AddCorrelationId replaces, only for the plain trace context
// propagator. The gateway sends no baggage, and the HTTP clients inject the context with
// DistributedContextPropagator.Current, not with this one.
Sdk.SetDefaultTextMapPropagator(new TraceContextPropagator());

// The errors the gateway answers itself carry the codes of the gateway, e.g. Gateway.RouteNotFound or
// RateLimit.Exceeded, so a client tells them from the errors of the services, which pass through unchanged.
builder.Services.AddCodedProblemDetails(GatewayErrors.ForStatus);

// Every trace starts in the gateway, and its id is the correlation id returned to the client.
builder.Services.AddCorrelationId();
builder.Services.AddRequestLogging();

// /health stays cheap: it reads the destinations the cluster health checks left, without calling the services.
builder.Services.AddHealthChecks()
    .AddCheck<ClusterAvailabilityHealthCheck>(ClusterAvailabilityHealthCheck.Name, tags: ["ready"]);
builder.Services.AddBuildingBlocksForwardedHeaders(builder.Configuration);

// Browsers reach only the gateway, so it alone answers CORS, for the origins of the Cors section.
builder.Services.AddGatewayCors(builder.Configuration);
builder.Services.AddRequestLimits(builder.Configuration);
builder.Services.AddGatewayRateLimiting(builder.Configuration);

// The gateway validates the access tokens like the services do and rejects the requests a route's policy refuses
// before they reach a service. The services still validate the token themselves: it is forwarded unchanged, and the
// gateway adds no identity headers.
builder.Services.AddBuildingBlocksJwtAuthentication(builder.Configuration);

// The routes and clusters live in the ReverseProxy section. The clusters name Aspire resources (http://identity-api),
// which service discovery resolves, so the gateway holds no service addresses. The routes of the OpenAPI documents
// come from the ApiReference section and exist only while the reference is exposed.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddApiReference(builder.Configuration)
    .AddServiceDiscoveryDestinationResolver();
builder.Services.AddGatewayOpenApi();

var app = builder.Build();

// First: with a TLS terminator in front, the client address and https come from its headers. YARP forwards both
// to the services in X-Forwarded-For and X-Forwarded-Proto, replacing whatever the client sent.
app.UseForwardedHeaders();

// Before the exception handler, so its 500 carries the correlation id and is logged with the final status too.
app.UseCorrelationId();
app.UseRequestLogging();

app.UseExceptionHandler();

// Errors of the gateway itself, such as the 404 of a path no route matches or the 401 and 403 of the authorization
// below, answer ProblemDetails like the services.
app.UseStatusCodePages();

// Before the authorization: a preflight carries no token, so it is answered here, also on the protected routes.
// The gateway's own errors get the CORS headers too, so a browser can read their ProblemDetails.
app.UseCors(GatewayCorsExtensions.PolicyName);

// A body over the limit is refused before anything is forwarded; the timeout covers the service's response.
app.UseRequestLimits();

app.UseAuthentication();

// After the authentication, which names the user of a valid token, and before the authorization, so refused requests
// count too. After CORS, so a browser can read the 429 and its Retry-After, while a preflight uses up no permit.
app.UseRateLimiter();

// Each route names its policy in the ReverseProxy section (anonymous, default or Admin). The challenge and the
// forbidden response come before the proxy pipeline, which turns the status code pages off only for the services.
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapApiReference();
app.MapGatewayOpenApi();

app.MapReverseProxy(proxy =>
{
    proxy.UseServiceResponsesAsIs();
    proxy.UseForwarderErrorProblemDetails();

    // A custom proxy pipeline replaces the default one, so its steps are added back. The active health checks run
    // on their own, as the HealthCheck section of each cluster sets them; a cluster left without a healthy
    // destination answers 503 at once (HealthyAndUnknown), described by the step above. The clusters enable no
    // passive health check: with one destination each, it would keep a service out for its reactivation period
    // after the service is back, which a successful probe cannot undo, so the step below does nothing.
    proxy.UseSessionAffinity();
    proxy.UseLoadBalancing();
    proxy.UsePassiveHealthChecks();
});

await app.RunAsync();

public partial class Program;
