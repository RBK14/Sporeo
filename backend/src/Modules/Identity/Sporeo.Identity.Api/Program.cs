using Sporeo.BuildingBlocks.Api.Cors;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Exceptions;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.Identity.Api;
using Sporeo.Identity.Api.RateLimiting;
using Sporeo.Identity.Core;
using Sporeo.Identity.Infrastructure;
using Sporeo.Identity.Infrastructure.Email;
using Sporeo.Identity.Infrastructure.Profiles;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var isMigrate = args.Contains("--migrate");

if (isMigrate)
{
    // The event bus records the registration event of the seeded administrator in the outbox;
    // the host never starts here, so identity-api delivers it later. No consumers, so none of their dependencies.
    builder.Services
        .AddDatabaseInitialization(builder.Configuration)
        .AddEventBus(builder.Configuration);
}
else
{
    builder.Services
        .AddCore()
        .AddDatabaseInitialization(builder.Configuration)
        .AddEventBus(builder.Configuration, bus => bus.AddProfileConsumers())
        .AddTokenServer(builder.Configuration, builder.Environment)
        .AddTokenValidation()
        .AddAccountTokens(builder.Configuration, builder.Environment)
        .AddEmail(builder.Configuration)
        .AddPresentation(builder.Configuration);

    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    // Minimal APIs throw on binding failures only in Development by default and otherwise answer an empty 400.
    // Throwing everywhere sends them through GlobalExceptionHandler, so every environment returns the ProblemDetails.
    builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
}

var app = builder.Build();

if (isMigrate)
{
    var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitialization");
    logger.LogInformation("Starting Identity database migrations.");
    await app.Services.InitializeDatabaseAsync();
    logger.LogInformation("Identity database migrations completed.");

    return;
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseAllowAllCors();
}

// Before authentication, so the limit also counts token requests that OpenIddict rejects on its own.
app.UseIdentityRateLimiter();

// Runs the OpenIddict server: it validates /connect/token requests before the endpoint, answers /connect/revoke
// and serves discovery and JWKS. The default scheme, the local validation, reads the access token of the request.
app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapOpenApiDocumentation();
app.MapEndpoints();

app.Run();

public partial class Program;
