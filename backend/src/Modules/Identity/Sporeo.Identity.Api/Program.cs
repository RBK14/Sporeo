using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Exceptions;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Identity.Api;
using Sporeo.Identity.Api.RateLimiting;
using Sporeo.Identity.Core;
using Sporeo.Identity.Infrastructure;
using Sporeo.Identity.Infrastructure.Email;
using Sporeo.Identity.Infrastructure.Profiles;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services
    .AddCore()
    .AddPersistence(builder.Configuration)
    .AddEventBus(builder.Configuration, bus =>
    {
        bus.AddProfileConsumers();
        bus.AddAccountConsumers();
    })
    .AddTokenServer(builder.Configuration, builder.Environment)
    .AddTokenValidation()
    .AddAccountTokens(builder.Configuration, builder.Environment)
    .AddEmail(builder.Configuration)
    .AddPresentation(builder.Configuration);

builder.Services.AddCodedProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Minimal APIs throw on binding failures only in Development by default and otherwise answer an empty 400.
// Throwing everywhere sends them through GlobalExceptionHandler, so every environment returns the ProblemDetails.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

var app = builder.Build();

// First: behind the gateway the client address and the scheme come from its headers. The rate limiter partitions
// by that address, and OpenIddict outside Development accepts only requests that arrived over HTTPS.
app.UseForwardedHeaders();

app.UseProblemResponses();

// Before authentication, so the limit also counts token requests that OpenIddict rejects on its own.
app.UseIdentityRateLimiter();

// Runs the OpenIddict server: it validates /connect/token requests before the endpoint, answers /connect/revoke
// and serves discovery and JWKS. The default scheme, the local validation, reads the access token of the request.
app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapOpenApiDocumentation();
app.MapEndpoints();

await app.RunAsync();

public partial class Program;
