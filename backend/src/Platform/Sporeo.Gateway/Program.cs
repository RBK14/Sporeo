using Microsoft.AspNetCore.Diagnostics;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Proxies;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddProblemDetails();
builder.Services.AddBuildingBlocksForwardedHeaders(builder.Configuration);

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

// Each route names its policy in the ReverseProxy section (anonymous, default or Admin). The challenge and the
// forbidden response come before the proxy pipeline, which turns the status code pages off only for the services.
app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();

app.MapReverseProxy(proxy =>
{
    // The responses of the services pass through as they are, empty error responses included, so the status code
    // pages above only ever describe the gateway's own errors. Over HTTP/1.1 the Content-Length: 0 of an empty response
    // already keeps them away, but over HTTP/2 (negotiated over TLS) an empty response may come without that header.
    proxy.Use((context, next) =>
    {
        if (context.Features.Get<IStatusCodePagesFeature>() is { } statusCodePages)
        {
            statusCodePages.Enabled = false;
        }

        return next(context);
    });

    // A custom proxy pipeline replaces the default one, so its steps are added back.
    proxy.UseSessionAffinity();
    proxy.UseLoadBalancing();
    proxy.UsePassiveHealthChecks();
});

await app.RunAsync();

public partial class Program;
