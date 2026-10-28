using Sporeo.Fixtures.Migrator;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddFixturesMigrator(builder.Configuration);

using var host = builder.Build();

var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitialization");
await DatabaseInitializer.InitializeAsync(host.Services, logger);

// Declared, so the ASP.NET Core source generator does not make it public: tests that reference this project next to
// the API would then see two public Program classes.
internal partial class Program;
