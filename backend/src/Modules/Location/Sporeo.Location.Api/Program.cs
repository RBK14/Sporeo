using Scalar.AspNetCore;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.Location.Api;
using Sporeo.Location.Api.Exceptions;
using Sporeo.Location.Api.Extensions;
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

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseAllowAllCors();
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapDefaultEndpoints();
app.UseRateLimiter();

app.MapEndpoints();

app.Run();

public partial class Program;
