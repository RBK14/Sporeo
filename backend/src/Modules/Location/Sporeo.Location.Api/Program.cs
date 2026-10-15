using Sporeo.BuildingBlocks.Infrastructure.Caching;
using Sporeo.Location.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services
    .AddBuildingBlocksCaching(builder.Configuration, "location-cache_")
    .AddLocationInfrastructure(builder.Configuration);

builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

app.MapDefaultEndpoints();

app.Run();

public partial class Program;
