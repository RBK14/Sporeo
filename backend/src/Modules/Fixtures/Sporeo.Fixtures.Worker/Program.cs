using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Infrastructure.Integration;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Worker;
using Sporeo.Fixtures.Worker.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

var isMigrate = args.Contains("--migrate");

if (isMigrate)
{
    // The seeder records the events of the monitored leagues in the outbox. The bus is never started here, so it
    // needs only the RabbitMQ connection string, not a running broker; the API and the worker deliver the events.
    builder.Services
        .AddDatabase(builder.Configuration)
        .AddBuildingBlocksEventBus<FixturesDbContext>(builder.Configuration, FixturesDomainEventQueues.EndpointPrefix);
}
else
{
    builder.Services
        .AddConfiguration(builder.Configuration)
        .AddApplication(includeDomainEventHandlers: true)
        .AddPersistence(builder.Configuration)
        .AddBuildingBlocksCaching(builder.Configuration, "fixtures-cache_")
        .AddIntegration(builder.Configuration)
        .AddEventBus(builder.Configuration)
        .AddServices(builder.Configuration);
}

var host = builder.Build();

if (isMigrate)
{
    var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitialization");
    await DatabaseInitializer.InitializeAsync(host.Services, logger);
    
    return;
}

host.Run();
