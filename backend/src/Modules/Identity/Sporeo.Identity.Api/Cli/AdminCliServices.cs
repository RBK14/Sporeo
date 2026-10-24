using Sporeo.Identity.Core;
using Sporeo.Identity.Infrastructure;
using Sporeo.Identity.Infrastructure.Email;

namespace Sporeo.Identity.Api.Cli;

/// <summary>
/// Composes the services of the administrator CLI.
/// </summary>
public static class AdminCliServices
{
    /// <summary>
    /// Adds what the administrator commands need: the use cases, the account and token stores, the event bus without
    /// consumers, the one-time account tokens and the e-mail delivery. No token server, validation or endpoints: the
    /// host never starts, it runs one command and exits.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration, the same as the API uses.</param>
    /// <param name="environment">The host environment.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddAdminCli(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment) =>
        services
            .AddCore()
            .AddDatabaseInitialization(configuration)
            // The registration event of a created account waits in the outbox until identity-api delivers it.
            .AddEventBus(configuration)
            .AddAccountTokens(configuration, environment)
            .AddEmail(configuration);
}
