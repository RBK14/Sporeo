using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Exceptions;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.Fixtures.Api;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services
    .AddApplication()
    .AddPersistence(builder.Configuration)
    // No external provider integration: only the worker calls TheSportsDB, so the API reads its catalog from the cache.
    .AddBuildingBlocksCaching(builder.Configuration, "fixtures-cache_")
    // Admin commands raise domain events and the catalog refresh request, which go to the outbox; the API only
    // publishes and delivers its outbox, the worker consumes.
    .AddBuildingBlocksEventBus<FixturesDbContext>(builder.Configuration, OutboxDatabase.SqlServer, FixturesDomainEventQueues.EndpointPrefix)
    .AddPresentation(builder.Configuration);

builder.Services.AddCodedProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Minimal APIs throw on binding failures only in Development by default and otherwise answer an empty 400.
// Throwing everywhere sends them through GlobalExceptionHandler, so every environment returns the ProblemDetails.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

var app = builder.Build();

app.UseProblemResponses();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapOpenApiDocumentation();
app.MapEndpoints();

app.Run();

public partial class Program;
