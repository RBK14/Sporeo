using Sporeo.BuildingBlocks.Api.Cors;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Exceptions;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.Identity.Api;
using Sporeo.Identity.Api.Cli;
using Sporeo.Identity.Api.RateLimiting;
using Sporeo.Identity.Core;
using Sporeo.Identity.Infrastructure;
using Sporeo.Identity.Infrastructure.Email;
using Sporeo.Identity.Infrastructure.Profiles;

// The administrator CLI runs one command and exits; its arguments stay away from the configuration of the host.
var cli = AdminCliParser.Parse(args);
if (cli.Error is not null)
{
    await Console.Error.WriteLineAsync(cli.Error);
    await Console.Error.WriteLineAsync(AdminCliParser.Usage);
    return AdminCliRunner.Failure;
}

var builder = WebApplication.CreateBuilder(cli.HostArgs);

builder.AddServiceDefaults();

var isMigrate = cli.HostArgs.Contains("--migrate");

if (isMigrate)
{
    // The event bus records the registration event of the seeded administrator in the outbox;
    // the host never starts here, so identity-api delivers it later. No consumers, so none of their dependencies.
    builder.Services
        .AddDatabaseInitialization(builder.Configuration)
        .AddEventBus(builder.Configuration);
}
else if (cli.Command is not null)
{
    builder.Services.AddAdminCli(builder.Configuration, builder.Environment);
}
else
{
    builder.Services
        .AddCore()
        .AddDatabaseInitialization(builder.Configuration)
        .AddEventBus(builder.Configuration, bus =>
        {
            bus.AddProfileConsumers();
            bus.AddAccountConsumers();
        })
        .AddTokenServer(builder.Configuration, builder.Environment)
        .AddTokenValidation()
        .AddAccountTokens(builder.Configuration, builder.Environment)
        .AddEmail(builder.Configuration)
        .AddPresentation(builder.Configuration);

    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    // Minimal APIs throw on binding failures only in Development by default and otherwise answer an empty 400.
    // Throwing everywhere sends them through GlobalExceptionHandler, so every environment returns the ProblemDetails.
    builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
}

var app = builder.Build();

if (isMigrate)
{
    var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitialization");
    logger.LogInformation("Starting Identity database migrations.");
    await app.Services.InitializeDatabaseAsync();
    logger.LogInformation("Identity database migrations completed.");

    return 0;
}

if (cli.Command is not null)
{
    var exitCode = await AdminCliRunner.RunAsync(app.Services, cli.Command, Console.Out);

    // Flushes the loggers, so the audit entry is written before the process exits.
    await app.DisposeAsync();

    return exitCode;
}

// First: behind the gateway the client address and the scheme come from its headers. The rate limiter partitions
// by that address, and OpenIddict outside Development accepts only requests that arrived over HTTPS.
app.UseForwardedHeaders();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseAllowAllCors();
}

// Before authentication, so the limit also counts token requests that OpenIddict rejects on its own.
app.UseIdentityRateLimiter();

// Runs the OpenIddict server: it validates /connect/token requests before the endpoint, answers /connect/revoke
// and serves discovery and JWKS. The default scheme, the local validation, reads the access token of the request.
app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapOpenApiDocumentation();
app.MapEndpoints();

await app.RunAsync();

return 0;

public partial class Program;
