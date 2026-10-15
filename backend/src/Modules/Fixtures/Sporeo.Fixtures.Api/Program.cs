using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.Fixtures.Api;
using Sporeo.Fixtures.Api.Exceptions;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Api.OpenApi;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Infrastructure.Integration;
using Sporeo.Fixtures.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services
    .AddApplication()
    .AddPersistence(builder.Configuration)
    .AddIntegration(builder.Configuration)
    // The API sends no messages itself, but the venue domain event handlers it registers depend on IEventBus.
    .AddBuildingBlocksEventBus(builder.Configuration, "fixtures-api")
    .AddBuildingBlocksCaching(builder.Configuration, "fixtures-cache_")
    .AddPresentation(builder.Configuration);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseAllowAllCors();
}

app.MapDefaultEndpoints();
app.MapOpenApiDocumentation();
app.MapEndpoints();

app.Run();

public partial class Program;
