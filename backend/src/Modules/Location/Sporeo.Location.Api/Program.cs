using Sporeo.BuildingBlocks.Api.Cors;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Exceptions;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.Location.Api;
using Sporeo.Location.Core;
using Sporeo.Location.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var isMigrate = args.Contains("--migrate");

if (isMigrate)
{
    builder.Services.AddDatabase(builder.Configuration);
}
else
{
    builder.Services
        .AddCore()
        .AddBuildingBlocksCaching(builder.Configuration, "location-cache_")
        .AddInfrastructure(builder.Configuration)
        .AddEventBus(builder.Configuration)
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
    logger.LogInformation("Starting Location database migrations.");
    await app.Services.InitializeDatabaseAsync();
    logger.LogInformation("Location database migrations completed.");

    return;
}

// First: behind the gateway the client address comes from its headers, and the search limits partition by it.
app.UseForwardedHeaders();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseAllowAllCors();
}

app.UseRateLimiter();

app.MapDefaultEndpoints();
app.MapOpenApiDocumentation();
app.MapEndpoints();

app.Run();

public partial class Program;
