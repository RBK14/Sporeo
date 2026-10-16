using Sporeo.BuildingBlocks.Infrastructure;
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
        .AddBuildingBlocksCaching(builder.Configuration, "location-cache_")
        .AddInfrastructure(builder.Configuration)
        .AddEventBus(builder.Configuration);

    builder.Services.AddProblemDetails();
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

app.MapDefaultEndpoints();

app.Run();

public partial class Program;
