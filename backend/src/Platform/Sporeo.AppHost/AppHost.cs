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

// The seeder records the events of the monitored leagues in the outbox. The task never starts the bus, so it needs
// only the RabbitMQ connection string, not a running broker; fixtures-api and fixtures-worker deliver the events.
var migrationTask = builder.AddProject<Projects.Sporeo_Fixtures_Worker>("fixtures-migration-task")
    .WithArgs("--migrate")
    .WithReference(fixturesDb)
    .WithReference(quartzDb)
    .WithReference(rabbitMq)
    .WaitFor(fixturesDb)
    .WaitFor(quartzDb);

var locationMigrationTask = builder.AddProject<Projects.Sporeo_Location_Api>("location-migration-task")
    .WithArgs("--migrate")
    .WithReference(locationDb)
    .WaitFor(locationDb);

// The migration task records the seeded administrator's registration event in the outbox. It never starts the bus,
// so it needs only the RabbitMQ connection string, not a running broker; identity-api delivers the event.
var identityMigrationTask = builder.AddProject<Projects.Sporeo_Identity_Api>("identity-migration-task")
    .WithArgs("--migrate")
    .WithReference(identityDb)
    .WithReference(rabbitMq)
    .WaitFor(identityDb);

// The development administrator is seeded only when the AppHost runs locally. A published manifest never carries
// the flag, and the Identity service refuses an enabled seed outside Development anyway.
if (builder.ExecutionContext.IsRunMode)
{
    var identityAdminPassword = builder.AddParameter("identity-admin-password", secret: true);

    identityMigrationTask
        .WithEnvironment("Identity__Seed__Enabled", "true")
        .WithEnvironment("Identity__Seed__AdminEmail", "admin@sporeo.local")
        .WithEnvironment("Identity__Seed__AdminPassword", identityAdminPassword);
}

var identityApi = builder.AddProject<Projects.Sporeo_Identity_Api>("identity-api")
    .WithReference(identityDb)
    .WithReference(rabbitMq)
    .WaitFor(rabbitMq)
    .WithUrlForEndpoint("http", url =>
    {
        url.DisplayText = "API Reference";
        url.Url = "/scalar/v1";
    })
    .WaitForCompletion(identityMigrationTask);

// The issuer is set explicitly: every token must carry the same iss, whichever address a client used to sign in.
// Locally that is the endpoint of identity-api. A published manifest would resolve the endpoint to the internal
// container address, so there the target environment sets the public HTTPS address instead.
if (builder.ExecutionContext.IsRunMode)
{
    identityApi.WithEnvironment("Identity__Tokens__Issuer", identityApi.GetEndpoint("http"));
}

// E-mails go to MailPit when the AppHost runs locally; its web UI shows them. A published manifest carries neither
// MailPit nor these settings, so there the target environment sets the real SMTP server and the frontend address.
if (builder.ExecutionContext.IsRunMode)
{
    var mailPit = builder.AddMailPit("mailpit");

    void UseLocalEmail(IResourceBuilder<ProjectResource> project) =>
        project
            .WithEnvironment("Email__Smtp__Host", mailPit.Resource.Host)
            .WithEnvironment("Email__Smtp__Port", mailPit.Resource.Port)
            .WithEnvironment("Email__Smtp__Security", "None")
            // The Vite dev server of the web app.
            .WithEnvironment("Identity__Frontend__BaseUrl", "http://localhost:5173")
            .WaitFor(mailPit);

    UseLocalEmail(identityApi);

    // The administrator CLI runs one command against the local database and exits; it starts only from the dashboard.
    // The command and the address come from parameters with defaults, so the AppHost never asks for them;
    // change them in the AppHost user secrets (Parameters:identity-admin-cli-command and -email).
    var adminCliCommand = builder.AddParameter("identity-admin-cli-command", "grant-admin");
    var adminCliEmail = builder.AddParameter("identity-admin-cli-email", "admin@sporeo.local");

    var identityAdminCli = builder.AddProject<Projects.Sporeo_Identity_Api>("identity-admin-cli")
        .WithArgs(context =>
        {
            context.Args.Add(ReferenceExpression.Create($"--{adminCliCommand}"));
            context.Args.Add(adminCliEmail);
        })
        .WithReference(identityDb)
        // Like --migrate, the CLI only records events in the outbox, so it needs no running broker.
        .WithReference(rabbitMq)
        .WaitForCompletion(identityMigrationTask)
        .WithExplicitStart();

    UseLocalEmail(identityAdminCli);
}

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

var fixturesApi = builder.AddProject<Projects.Sporeo_Fixtures_Api>("fixtures-api")
    .WithReference(fixturesDb)
    .WithReference(redis)
    .WithReference(rabbitMq)
    .WithEnvironment("ExternalProviders__TheSportsDb__ApiKey", theSportsDbApiKey)
    .WithUrlForEndpoint("http", url =>
    {
        url.DisplayText = "API Reference";
        url.Url = "/scalar/v1";
    })
    .WaitFor(redis)
    .WaitFor(rabbitMq)
    .WaitForCompletion(migrationTask);

// The authority is the issuer of identity-api, not an internal address: the discovery document lists the signing
// keys under the issuer, and the JwtBearer backchannel does not use service discovery. JwtBearer reads the document
// on the first authenticated request, so fixtures-api does not wait for identity-api. Locally the issuer is plain
// HTTP; a published manifest carries neither setting, so there the target environment sets the public HTTPS address
// of the Identity service, which the fixtures-api container must reach.
if (builder.ExecutionContext.IsRunMode)
{
    fixturesApi
        .WithEnvironment("Authentication__Jwt__Authority", identityApi.GetEndpoint("http"))
        .WithEnvironment("Authentication__Jwt__RequireHttpsMetadata", "false");
}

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
