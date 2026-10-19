var builder = DistributedApplication.CreateBuilder(args);

var sqlPassword = builder.AddParameter("sql-password", secret: true);
var theSportsDbApiKey = builder.AddParameter("thesportsdb-apikey", secret: true);
var googleGeocodingApiKey = builder.AddParameter("google-geocoding-apikey", secret: true);
var googlePlacesApiKey = builder.AddParameter("google-places-apikey", secret: true);

var redis = builder.AddRedis("redis");

// The masstransit/rabbitmq image ships the delayed message exchange plugin that delayed redeliveries rely on,
// together with the management UI.
var rabbitMq = builder.AddRabbitMQ("rabbitmq")
    .WithImage("masstransit/rabbitmq")
    .WithImageTag("4.3")
    .WithHttpEndpoint(targetPort: 15672, name: "management")
    .WithDataVolume("rabbitmq-data");

var sqlServer = builder.AddSqlServer("sql-server", password: sqlPassword)
    .WithDataVolume("sql-server-data");

var fixturesDb = sqlServer.AddDatabase("fixtures-db", "Fixtures");
var quartzDb = sqlServer.AddDatabase("quartz-db", "Quartz");
var locationDb = sqlServer.AddDatabase("location-db", "Location");
var identityDb = sqlServer.AddDatabase("identity-db", "Identity");

var migrationTask = builder.AddProject<Projects.Sporeo_Fixtures_Worker>("fixtures-migration-task")
    .WithArgs("--migrate")
    .WithReference(fixturesDb)
    .WithReference(quartzDb)
    .WaitFor(fixturesDb)
    .WaitFor(quartzDb);

var locationMigrationTask = builder.AddProject<Projects.Sporeo_Location_Api>("location-migration-task")
    .WithArgs("--migrate")
    .WithReference(locationDb)
    .WaitFor(locationDb);

var identityMigrationTask = builder.AddProject<Projects.Sporeo_Identity_Api>("identity-migration-task")
    .WithArgs("--migrate")
    .WithReference(identityDb)
    .WaitFor(identityDb);

builder.AddProject<Projects.Sporeo_Identity_Api>("identity-api")
    .WithReference(identityDb)
    .WithUrlForEndpoint("http", url =>
    {
        url.DisplayText = "API Reference";
        url.Url = "/scalar/v1";
    })
    .WaitForCompletion(identityMigrationTask);

builder.AddProject<Projects.Sporeo_Location_Api>("location-api")
    .WithReference(locationDb)
    .WithReference(redis)
    .WithReference(rabbitMq)
    .WithEnvironment("Geocoding__Google__ApiKey", googleGeocodingApiKey)
    .WithEnvironment("Search__Google__ApiKey", googlePlacesApiKey)
    .WithUrlForEndpoint("http", url =>
    {
        url.DisplayText = "API Reference";
        url.Url = "/scalar/v1";
    })
    .WaitFor(redis)
    .WaitFor(rabbitMq)
    .WaitForCompletion(locationMigrationTask);

builder.AddProject<Projects.Sporeo_Fixtures_Api>("fixtures-api")
    .WithReference(fixturesDb)
    .WithReference(redis)
    .WithEnvironment("ExternalProviders__TheSportsDb__ApiKey", theSportsDbApiKey)
    .WithUrlForEndpoint("http", url =>
    {
        url.DisplayText = "API Reference";
        url.Url = "/scalar/v1";
    })
    .WaitFor(redis)
    .WaitForCompletion(migrationTask);

builder.AddProject<Projects.Sporeo_Fixtures_Worker>("fixtures-worker")
    .WithReference(fixturesDb)
    .WithReference(quartzDb)
    .WithReference(redis)
    .WithReference(rabbitMq)
    .WithEnvironment("ExternalProviders__TheSportsDb__ApiKey", theSportsDbApiKey)
    .WaitFor(redis)
    .WaitFor(rabbitMq)
    .WaitForCompletion(migrationTask);

builder.Build().Run();
