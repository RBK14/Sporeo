using Sporeo.BuildingBlocks.Api.Cors;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Exceptions;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.Fixtures.Api;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Infrastructure.Integration;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services
    .AddApplication()
    .AddPersistence(builder.Configuration)
    .AddIntegration(builder.Configuration)
    .AddBuildingBlocksCaching(builder.Configuration, "fixtures-cache_")
    // Admin commands raise domain events, which the context sends to the outbox; the API only publishes and
    // delivers its outbox, the worker consumes.
    .AddBuildingBlocksEventBus<FixturesDbContext>(builder.Configuration, FixturesDomainEventQueues.EndpointPrefix)
    .AddPresentation(builder.Configuration);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Minimal APIs throw on binding failures only in Development by default and otherwise answer an empty 400.
// Throwing everywhere sends them through GlobalExceptionHandler, so every environment returns the ProblemDetails.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

var app = builder.Build();

app.UseExceptionHandler();

// JwtBearer and the authorization middleware answer 401 and 403 without a body, while the OpenAPI document
// describes them as ProblemDetails. The status code pages write the ProblemDetails of every such empty response.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseAllowAllCors();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapOpenApiDocumentation();
app.MapEndpoints();

app.Run();

public partial class Program;
