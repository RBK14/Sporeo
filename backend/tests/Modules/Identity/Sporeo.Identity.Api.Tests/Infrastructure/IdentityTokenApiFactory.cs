using System.Text.Json;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Infrastructure;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Messaging.Contracts.Events;
using Sporeo.Testing.SqlServer;

namespace Sporeo.Identity.Api.Tests.Infrastructure;

/// <summary>
/// Hosts the Identity API over a fresh SQL Server test database (LocalDB, or the server from SPOREO_TEST_SQLSERVER),
/// migrated and seeded like <c>--migrate</c> does,
/// with the development administrator. OpenIddict revokes token chains with bulk updates, which the EF Core
/// in-memory provider does not support, so the token flow needs SQL Server.
/// </summary>
public class IdentityTokenApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Issuer = "http://localhost/";
    public const string AdminEmail = "admin@sporeo.local";
    public const string AdminPassword = "Admin123!";
    public const string UserPassword = "Player123";
    public const string RabbitMqConnectionString = "amqp://guest:guest@localhost:5672";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected virtual string DatabaseName => "Sporeo_Identity_Token_Tests";

    protected virtual IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
    {
        // No leeway, so a reused refresh token revokes its session at once.
        ["Identity:Tokens:RefreshTokenReuseLeeway"] = "00:00:00",
        ["Identity:RateLimiting:Password:PermitLimit"] = "10000",
        ["Identity:RateLimiting:Refresh:PermitLimit"] = "10000",
        ["Identity:RateLimiting:Register:PermitLimit"] = "10000"
    };

    public async Task InitializeAsync()
    {
        await SqlServerTestDatabase.EnsureAvailableAsync();
        await SqlServerTestDatabase.RecreateDatabaseAsync(DatabaseName);
        await Services.InitializeDatabaseAsync();
    }

    public new async Task DisposeAsync() => await base.DisposeAsync();

    /// <summary>
    /// Creates an account with its own e-mail address, so tests that lock it out or change it stay independent.
    /// </summary>
    public async Task<(Guid Id, string Email)> CreateUserAsync(params string[] roles)
    {
        var email = $"user-{Guid.NewGuid():N}@sporeo.local";

        await using var scope = Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(email, UserPassword, roles.Length == 0 ? [Roles.User] : roles, EmailConfirmed: true, "Player"));

        return (result.Value, email);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting("ConnectionStrings:identity-db", SqlServerTestDatabase.CreateConnectionString(DatabaseName));
        builder.UseSetting("Identity:Seed:Enabled", "true");
        builder.UseSetting("Identity:Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Identity:Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Identity:Tokens:Issuer", Issuer);
        builder.UseSetting("ConnectionStrings:rabbitmq", RabbitMqConnectionString);

        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        // No broker in tests: the bus and the outbox delivery stay stopped, so published events remain in
        // identity.OutboxMessage, where the tests read them.
        builder.ConfigureTestServices(services => services.RemoveAll<IHostedService>());
    }

    /// <summary>
    /// Reads the registration events of the account that wait in the outbox.
    /// </summary>
    public async Task<IReadOnlyList<UserRegisteredIntegrationEvent>> GetOutboxRegistrationsAsync(Guid userId)
    {
        await using var scope = Services.CreateAsyncScope();
        var messages = await scope.ServiceProvider.GetRequiredService<IdentityDbContext>()
            .Set<OutboxMessage>()
            .AsNoTracking()
            .Where(message => message.MessageId == userId)
            .ToListAsync();

        return messages
            .Where(message => message.MessageType.Contains(nameof(UserRegisteredIntegrationEvent)))
            .Select(message => JsonSerializer.Deserialize<OutboxEnvelope>(message.Body, JsonOptions)!.Message)
            .ToList();
    }

    // The outbox stores the serialized MassTransit envelope; the event itself is its "message".
    private sealed record OutboxEnvelope(UserRegisteredIntegrationEvent Message);
}
