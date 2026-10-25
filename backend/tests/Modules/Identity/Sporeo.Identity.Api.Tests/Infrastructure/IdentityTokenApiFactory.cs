using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.EmailConfirmation.Commands.SendEmailConfirmation;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Commands.DeleteUserProfile;
using Sporeo.Identity.Core.Profiles.Model;
using Sporeo.Identity.Infrastructure;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Messaging.Contracts.Events;
using Sporeo.Testing.AspNetCore;
using Sporeo.Testing.MassTransit;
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
    public const string FrontendBaseUrl = "http://localhost:5173/";

    /// <summary>
    /// Gets the e-mails the API has sent; no SMTP server is reached in tests.
    /// </summary>
    public FakeEmailSender Emails { get; } = new();

    protected virtual string DatabaseName => "Sporeo_Identity_Token_Tests";

    protected virtual string EnvironmentName => Environments.Development;

    protected virtual IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
    {
        // No leeway, so a reused refresh token revokes its session at once.
        ["Identity:Tokens:RefreshTokenReuseLeeway"] = "00:00:00",
        ["Identity:RateLimiting:Password:PermitLimit"] = "10000",
        ["Identity:RateLimiting:Refresh:PermitLimit"] = "10000",
        ["Identity:RateLimiting:Register:PermitLimit"] = "10000",
        ["Identity:RateLimiting:ForgotPassword:PermitLimit"] = "10000",
        ["Identity:RateLimiting:ResetPassword:PermitLimit"] = "10000",
        ["Identity:RateLimiting:DeleteAccount:PermitLimit"] = "10000",
        ["Identity:RateLimiting:ConfirmEmail:PermitLimit"] = "10000",
        ["Identity:RateLimiting:ResendConfirmation:PermitLimit"] = "10000"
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

    /// <summary>
    /// Creates an account whose e-mail address is not confirmed yet, as sign-up does.
    /// </summary>
    public async Task<(Guid Id, string Email)> CreateUnconfirmedUserAsync()
    {
        var email = $"user-{Guid.NewGuid():N}@sporeo.local";

        await using var scope = Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(email, UserPassword, [Roles.User], EmailConfirmed: false, "Player"));

        return (result.Value, email);
    }

    /// <summary>
    /// Sends the confirmation e-mail of an account the way the registration consumer does; the bus is stopped in tests.
    /// </summary>
    public async Task SendEmailConfirmationAsync(Guid userId)
    {
        await using var scope = Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SendEmailConfirmationCommand(userId));

        result.IsSuccess.Should().BeTrue();
    }

    /// <summary>
    /// Creates the profile of an account the way the registration consumer does; the bus is stopped in tests.
    /// </summary>
    public async Task CreateProfileAsync(Guid userId, string displayName = "Player")
    {
        await using var scope = Services.CreateAsyncScope();
        var now = DateTimeOffset.UtcNow;

        await scope.ServiceProvider.GetRequiredService<IUserProfileStore>().TryCreateAsync(new UserProfile
        {
            UserId = userId,
            DisplayName = displayName,
            CreatedAt = now,
            UpdatedAt = now
        });
    }

    /// <summary>
    /// Deletes the profile of a deleted account the way the deletion consumer does; the bus is stopped in tests.
    /// </summary>
    public async Task DeleteProfileAsync(Guid userId)
    {
        await using var scope = Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new DeleteUserProfileCommand(userId));

        result.IsSuccess.Should().BeTrue();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        builder.UseSetting("ConnectionStrings:identity-db", SqlServerTestDatabase.CreateConnectionString(DatabaseName));
        builder.UseSetting("Identity:Seed:Enabled", "true");
        builder.UseSetting("Identity:Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Identity:Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Identity:Tokens:Issuer", Issuer);
        builder.UseSetting("ConnectionStrings:rabbitmq", RabbitMqConnectionString);
        builder.UseSetting("Email:Smtp:Host", "localhost");
        builder.UseSetting("Email:Smtp:Security", "None");
        builder.UseSetting("Identity:Frontend:BaseUrl", FrontendBaseUrl);

        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        // No broker in tests: the bus and the outbox delivery stay stopped, so published events remain in
        // identity.OutboxMessage, where the tests read them.
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.AddTestRemoteIpAddress();
        });
    }

    /// <summary>
    /// Reads the registration events of the account that wait in the outbox.
    /// </summary>
    public async Task<IReadOnlyList<UserRegisteredIntegrationEvent>> GetOutboxRegistrationsAsync(Guid userId)
    {
        await using var scope = Services.CreateAsyncScope();

        return await OutboxMessages.ReadAsync<UserRegisteredIntegrationEvent>(
            scope.ServiceProvider.GetRequiredService<IdentityDbContext>(),
            userId);
    }

    /// <summary>
    /// Reads the deletion events of the account that wait in the outbox.
    /// </summary>
    public async Task<IReadOnlyList<UserDeletedIntegrationEvent>> GetOutboxDeletionsAsync(Guid userId)
    {
        await using var scope = Services.CreateAsyncScope();
        var deletions = await OutboxMessages.ReadAsync<UserDeletedIntegrationEvent>(
            scope.ServiceProvider.GetRequiredService<IdentityDbContext>());

        return deletions.Where(deletion => deletion.UserId == userId).ToArray();
    }
}
