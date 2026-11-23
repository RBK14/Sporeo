using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

/// <summary>
/// How an AppHost runs the system: the development AppHost and the end-to-end AppHost differ only here.
/// </summary>
/// <param name="PersistData">Whether the database and the broker keep their data in volumes between runs.</param>
/// <param name="WebOrigin">
/// The address of the web app: the frontend address in the e-mails and the origin the gateway allows.
/// </param>
/// <param name="MailPitHttpPort">
/// The fixed host port of the MailPit web UI and API, or <see langword="null"/> for one chosen by Aspire.
/// </param>
internal sealed record SporeoTopologyOptions(bool PersistData, string WebOrigin, int? MailPitHttpPort = null);

/// <summary>
/// The resources an AppHost may still configure after <see cref="SporeoTopology.AddSporeo"/>.
/// </summary>
internal sealed record SporeoResources(
    IResourceBuilder<ProjectResource> IdentityApi,
    IResourceBuilder<ProjectResource> FixturesApi,
    IResourceBuilder<ProjectResource> LocationApi,
    IResourceBuilder<ProjectResource> FixturesWorker,
    IResourceBuilder<ProjectResource> Gateway);

/// <summary>
/// The whole system: databases, cache, broker, migrators, microservice processes and the gateway.
/// </summary>
/// <remarks>
/// Compiled into both Sporeo.AppHost and Sporeo.E2E.AppHost (linked source file), so the two environments cannot drift
/// apart. Each AppHost references the same projects, so the generated <c>Projects</c> types exist in both.
/// </remarks>
internal static class SporeoTopology
{
    public static SporeoResources AddSporeo(this IDistributedApplicationBuilder builder, SporeoTopologyOptions options)
    {
        var postgresPassword = builder.AddParameter("postgres-password", secret: true);
        var theSportsDbApiKey = builder.AddParameter("thesportsdb-apikey", secret: true);
        var googleGeocodingApiKey = builder.AddParameter("google-geocoding-apikey", secret: true);
        var googlePlacesApiKey = builder.AddParameter("google-places-apikey", secret: true);

        var redis = builder.AddRedis("redis");

        // The masstransit/rabbitmq image ships the delayed message exchange plugin that delayed redeliveries rely on,
        // together with the management UI.
        var rabbitMq = builder.AddRabbitMQ("rabbitmq")
            .WithImage("masstransit/rabbitmq")
            .WithImageTag("4.3")
            .WithHttpEndpoint(targetPort: 15672, name: "management");

        var postgres = builder.AddPostgres("postgres", password: postgresPassword)
            .WithImage("postgis/postgis")
            .WithImageTag("18-3.6-alpine");

        if (options.PersistData)
        {
            rabbitMq.WithDataVolume("rabbitmq-data");
            postgres.WithDataVolume("postgres-data");
        }

        var locationDb = postgres.AddDatabase("location-db", "location");
        var identityDb = postgres.AddDatabase("identity-db", "identity");
        var fixturesDb = postgres.AddDatabase("fixtures-db", "fixtures");
        var quartzDb = postgres.AddDatabase("quartz-db", "quartz");

        // The one-shot jobs (fixtures-migrator, location-migrator, identity-migrator and identity-admin-cli) are projects
        // of their own, without endpoints. A project run by two resources gives both the endpoints of its launch
        // profile, so they would share its ports. No two resources may declare the same port either: Aspire puts a
        // proxy on each endpoint port, and a proxy owned by a resource that has exited, such as a migrator, holds every
        // connection to the other.
        //
        // The migrators of Fixtures and Identity record the events of their seed in the outbox. They never start the
        // bus, so they do not wait for the broker; the services deliver the events. They still take its connection
        // string, the same one as the services: the outbox stores the destination addresses built from its host and
        // virtual host.
        var fixturesMigrator = builder.AddProject<Projects.Sporeo_Fixtures_Migrator>("fixtures-migrator")
            .WithReference(fixturesDb)
            .WithReference(quartzDb)
            .WithReference(rabbitMq)
            .WaitFor(fixturesDb)
            .WaitFor(quartzDb);

        var locationMigrator = builder.AddProject<Projects.Sporeo_Location_Migrator>("location-migrator")
            .WithReference(locationDb)
            .WaitFor(locationDb);

        var identityMigrator = builder.AddProject<Projects.Sporeo_Identity_Migrator>("identity-migrator")
            .WithReference(identityDb)
            .WithReference(rabbitMq)
            .WaitFor(identityDb);

        // The development administrator is seeded only when the AppHost runs locally. A published manifest never
        // carries the flag, and the migrator refuses an enabled seed outside Development anyway.
        if (builder.ExecutionContext.IsRunMode)
        {
            var identityAdminPassword = builder.AddParameter("identity-admin-password", secret: true);

            identityMigrator
                .WithEnvironment("Identity__Seed__Enabled", "true")
                .WithEnvironment("Identity__Seed__AdminEmail", "admin@sporeo.local")
                .WithEnvironment("Identity__Seed__AdminPassword", identityAdminPassword);
        }

        var identityApi = builder.AddProject<Projects.Sporeo_Identity_Api>("identity-api")
            .WithReference(identityDb)
            .WithReference(rabbitMq)
            .WaitFor(rabbitMq)
            .WithHttpHealthCheck("/health")
            .WaitForCompletion(identityMigrator);

        // E-mails go to MailPit when the AppHost runs locally; its web UI shows them. A published manifest carries
        // neither MailPit nor these settings, so there the target environment sets the real SMTP server and the
        // frontend address.
        if (builder.ExecutionContext.IsRunMode)
        {
            // Without the reverse DNS lookup of the client: inside Docker it can hold the SMTP greeting for seconds,
            // and the password reset sends its e-mail while the request waits.
            var mailPit = builder.AddMailPit("mailpit", httpPort: options.MailPitHttpPort)
                .WithEnvironment("MP_SMTP_DISABLE_RDNS", "true");

            void UseLocalEmail(IResourceBuilder<ProjectResource> project) =>
                project
                    .WithEnvironment("Email__Smtp__Host", mailPit.Resource.Host)
                    .WithEnvironment("Email__Smtp__Port", mailPit.Resource.Port)
                    .WithEnvironment("Email__Smtp__Security", "None")
                    .WithEnvironment("Identity__Frontend__BaseUrl", options.WebOrigin)
                    .WaitFor(mailPit);

            UseLocalEmail(identityApi);

            // The administrator CLI runs one command against the local database and exits; it starts only from the
            // dashboard. The command and the address come from parameters with defaults, so the AppHost never asks for
            // them; change them in the AppHost user secrets (Parameters:identity-admin-cli-command and -email).
            var adminCliCommand = builder.AddParameter("identity-admin-cli-command", "grant-admin");
            var adminCliEmail = builder.AddParameter("identity-admin-cli-email", "admin@sporeo.local");

            var identityAdminCli = builder.AddProject<Projects.Sporeo_Identity_AdminCli>("identity-admin-cli")
                .WithArgs(context =>
                {
                    context.Args.Add(ReferenceExpression.Create($"--{adminCliCommand}"));
                    context.Args.Add(adminCliEmail);
                })
                .WithReference(identityDb)
                // Like the migrator, the CLI only records events in the outbox, so it needs no running broker.
                .WithReference(rabbitMq)
                .WaitForCompletion(identityMigrator)
                .WithExplicitStart();

            UseLocalEmail(identityAdminCli);
        }

        var locationApi = builder.AddProject<Projects.Sporeo_Location_Api>("location-api")
            .WithReference(locationDb)
            .WithReference(redis)
            .WithReference(rabbitMq)
            .WithEnvironment("Geocoding__Google__ApiKey", googleGeocodingApiKey)
            .WithEnvironment("Search__Google__ApiKey", googlePlacesApiKey)
            .WaitFor(redis)
            .WaitFor(rabbitMq)
            .WithHttpHealthCheck("/health")
            .WaitForCompletion(locationMigrator);

        var fixturesApi = builder.AddProject<Projects.Sporeo_Fixtures_Api>("fixtures-api")
            .WithReference(fixturesDb)
            .WithReference(redis)
            .WithReference(rabbitMq)
            // No TheSportsDB key: only fixtures-worker calls the provider, the API reads the catalog it caches.
            .WaitFor(redis)
            .WaitFor(rabbitMq)
            .WithHttpHealthCheck("/health")
            .WaitForCompletion(fixturesMigrator);

        // The only public entry point: it routes each path prefix to its service, found through service discovery.
        // Only the gateway has external endpoints; the APIs above stay internal and answer no CORS, so browsers go
        // through the gateway. It waits until each API answers its /health, not only until the process runs:
        // otherwise its first probes hit services still starting, and two failures in a row take one out of its
        // cluster. That /health depends neither on the broker nor on the external providers, whose checks report
        // Degraded (200), so their outage does not hold it back.
        var gateway = builder.AddProject<Projects.Sporeo_Gateway>("gateway")
            .WithReference(identityApi)
            .WithReference(fixturesApi)
            .WithReference(locationApi)
            .WithExternalHttpEndpoints()
            // One Scalar reference for all the services: the gateway shows the OpenAPI document of each of them.
            .WithUrlForEndpoint("http", url =>
            {
                url.DisplayText = "API Reference";
                url.Url = "/scalar";
            })
            // The readiness of the gateway itself. A service down behind it leaves /health Degraded, still 200, so it
            // never takes the gateway out.
            .WithHttpHealthCheck("/health")
            .WaitFor(identityApi)
            .WaitFor(fixturesApi)
            .WaitFor(locationApi);

        if (builder.ExecutionContext.IsRunMode)
        {
            // The issuer is set explicitly: every token carries the address of the gateway, the only one the clients
            // know, whichever address a client used to sign in. The discovery document lists its endpoints, JWKS among
            // them, under the issuer, so they point at the gateway too. A published manifest would resolve the endpoint
            // to the internal container address, so there the target environment sets the public HTTPS address of the
            // gateway instead.
            identityApi.WithEnvironment("Identity__Tokens__Issuer", gateway.GetEndpoint("http"));

            // The authority is the issuer, so fixtures-api and the gateway itself read discovery and the signing keys
            // through the gateway, whose /.well-known route sends them on to identity-api; the JwtBearer backchannel
            // does not use service discovery. JwtBearer reads the document on the first authenticated request, so
            // neither waits for the gateway. Locally the issuer is plain HTTP; a published manifest carries neither
            // setting, so there the target environment sets the public HTTPS address of the gateway.
            foreach (var resource in new[] { fixturesApi, gateway })
            {
                resource
                    .WithEnvironment("Authentication__Jwt__Authority", gateway.GetEndpoint("http"))
                    .WithEnvironment("Authentication__Jwt__RequireHttpsMetadata", "false");
            }

            // The local web app calls the backend through the gateway. A published manifest allows no origin, so there
            // the target environment lists the address of its web app.
            gateway.WithEnvironment("Cors__AllowedOrigins__0", options.WebOrigin);

            // The documents of the services list the gateway as their server, so the requests sent from its Scalar
            // reference go through the gateway and its policies. A published manifest leaves the servers to the target
            // environment.
            foreach (var service in new[] { identityApi, fixturesApi, locationApi })
            {
                service
                    .WithEnvironment("ApiDocumentation__Servers__0__Url", gateway.GetEndpoint("http"))
                    .WithEnvironment("ApiDocumentation__Servers__0__Description", "Sporeo Gateway");
            }

            // Locally the gateway reaches the services from loopback, so the services trust its forwarded headers from
            // there: their rate limits then partition by the real client. A published manifest leaves the lists empty,
            // so there the target environment names the network of its gateway.
            foreach (var service in new[] { identityApi, locationApi })
            {
                service
                    .WithEnvironment("ForwardedHeaders__KnownNetworks__0", "127.0.0.0/8")
                    .WithEnvironment("ForwardedHeaders__KnownNetworks__1", "::1/128");
            }
        }

        var fixturesWorker = builder.AddProject<Projects.Sporeo_Fixtures_Worker>("fixtures-worker")
            .WithReference(fixturesDb)
            .WithReference(quartzDb)
            .WithReference(redis)
            .WithReference(rabbitMq)
            .WithEnvironment("ExternalProviders__TheSportsDb__ApiKey", theSportsDbApiKey)
            .WaitFor(redis)
            .WaitFor(rabbitMq)
            .WaitForCompletion(fixturesMigrator);

        return new SporeoResources(identityApi, fixturesApi, locationApi, fixturesWorker, gateway);
    }
}
