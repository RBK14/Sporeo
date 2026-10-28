using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Infrastructure.Tests;

/// <summary>
/// Builds the account services over a fresh in-memory database.
/// The in-memory provider ignores transactions, so rollback is not covered here.
/// </summary>
internal static class AccountsTestHost
{
    public const string AdminEmail = "admin@sporeo.local";
    public const string AdminPassword = "Admin123!";

    public static ServiceProvider Create(
        IDictionary<string, string?>? settings = null,
        string environmentName = "Development",
        bool withAccountTokens = false)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings ?? new Dictionary<string, string?>())
            .Build();

        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);

        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(environment);
        services.AddDbContext<IdentityDbContext>(options => options
            .UseInMemoryDatabase(databaseName)
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        // The in-memory provider has no outbox; tests read the published events from this substitute.
        services.AddSingleton(Substitute.For<IEventBus>());
        // The seed of the migrator: the tests seed the roles and, when enabled, the development administrator.
        services.AddAccounts(configuration).AddDatabaseSeed(configuration);

        if (withAccountTokens)
        {
            // The Data Protection keys go to the in-memory database as well.
            services.AddAccountTokens(configuration, environment);
        }

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    public static Dictionary<string, string?> EmailConfirmationRequired() => new()
    {
        ["Identity:Accounts:EmailConfirmation:Required"] = "true"
    };

    public static Dictionary<string, string?> SeedEnabled(string? password = AdminPassword) => new()
    {
        ["Identity:Seed:Enabled"] = "true",
        ["Identity:Seed:AdminEmail"] = AdminEmail,
        ["Identity:Seed:AdminPassword"] = password
    };
}
