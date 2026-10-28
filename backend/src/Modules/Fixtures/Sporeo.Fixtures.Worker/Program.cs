using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Infrastructure.Integration;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

builder.Services
    .AddConfiguration(builder.Configuration)
    .AddApplication(includeDomainEventHandlers: true)
    .AddCatalogRefresh()
    .AddPersistence(builder.Configuration)
    .AddBuildingBlocksCaching(builder.Configuration, "fixtures-cache_")
    .AddIntegration(builder.Configuration)
    .AddEventBus(builder.Configuration)
    .AddServices(builder.Configuration);

var host = builder.Build();

host.Run();
