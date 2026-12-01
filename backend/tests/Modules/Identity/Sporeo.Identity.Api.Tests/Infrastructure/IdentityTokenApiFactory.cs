// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Sporeo.Identity.AdminCli;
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
using Sporeo.Identity.Migrator;
using Sporeo.Testing.AspNetCore;
using Sporeo.Testing.MassTransit;
using Sporeo.Testing.Postgres;

namespace Sporeo.Identity.Api.Tests.Infrastructure;

/// <summary>
/// Hosts the Identity API over a fresh PostgreSQL test database (a Testcontainers container, see
/// <see cref="PostgresTestDatabase"/>), migrated and seeded by the composition of <c>Sporeo.Identity.Migrator</c>,
/// with the development administrator. OpenIddict revokes token chains with bulk updates, which the EF Core
/// in-memory provider does not support, so the token flow needs a real database.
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
        await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);

        await using var migrator = CreateMigratorServices();
        await migrator.InitializeDatabaseAsync();
    }

    /// <summary>
    /// Builds the services of the migrator over the test database and the settings of the API. The migrator runs in
    /// Development, as in the AppHost, so it accepts the seed of the development administrator.
    /// </summary>
    public ServiceProvider CreateMigratorServices()
    {
        var services = CreateHostServices(CreateEnvironment(Environments.Development));
        services.AddIdentityMigrator(CreateConfiguration());

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    /// <summary>
    /// Builds the services of the administrator CLI over the test database and the settings of the API. The e-mails
    /// go to <see cref="Emails"/>, so the tests read the links the CLI sends.
    /// </summary>
    /// <param name="configure">Changes applied after the composition of the CLI, for example a test interceptor.</param>
    /// <param name="settings">Settings of the CLI alone, on top of those of the API.</param>
    public ServiceProvider CreateAdminCliServices(
        Action<IServiceCollection>? configure = null,
        IReadOnlyDictionary<string, string?>? settings = null)
    {
        var environment = CreateEnvironment(EnvironmentName);
        var services = CreateHostServices(environment);
        services.AddAdminCli(CreateConfiguration(settings), environment);
        services.RemoveAll<IEmailSender>();
        services.AddSingleton<IEmailSender>(Emails);
        configure?.Invoke(services);

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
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

        await scope.ServiceProvider.GetRequiredService<IUserProfileRepository>().TryCreateAsync(new UserProfile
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

        foreach (var (key, value) in CreateSettings())
        {
            builder.UseSetting(key, value);
        }

        // No broker in tests: the bus and the outbox delivery stay stopped, so published events remain in
        // identity.outbox_message, where the tests read them.
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.AddTestRemoteIpAddress();
        });
    }

    /// <summary>
    /// Gets the connection string of the test database, shared by the API, the migrator and the CLI.
    /// </summary>
    public string ConnectionString => PostgresTestDatabase.CreateConnectionString(DatabaseName);

    // The API, the migrator and the CLI share the database and the settings, as they do in the AppHost.
    private Dictionary<string, string?> CreateSettings()
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:identity-db"] = ConnectionString,
            ["Identity:Seed:Enabled"] = "true",
            ["Identity:Seed:AdminEmail"] = AdminEmail,
            ["Identity:Seed:AdminPassword"] = AdminPassword,
            ["Identity:Tokens:Issuer"] = Issuer,
            ["ConnectionStrings:rabbitmq"] = RabbitMqConnectionString,
            ["Email:Smtp:Host"] = "localhost",
            ["Email:Smtp:Security"] = "None",
            ["Identity:Frontend:BaseUrl"] = FrontendBaseUrl
        };

        foreach (var (key, value) in Settings)
        {
            settings[key] = value;
        }

        return settings;
    }

    private IConfiguration CreateConfiguration(IReadOnlyDictionary<string, string?>? overrides = null) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(CreateSettings())
            .AddInMemoryCollection(overrides ?? new Dictionary<string, string?>())
            .Build();

    private static IHostEnvironment CreateEnvironment(string environmentName) => new HostingEnvironment
    {
        EnvironmentName = environmentName,
        ApplicationName = "Sporeo.Identity.Api.Tests",
        ContentRootPath = AppContext.BaseDirectory
    };

    private static ServiceCollection CreateHostServices(IHostEnvironment environment)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(environment);

        return services;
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
