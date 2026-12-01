// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Sporeo.Identity.Core;
using Sporeo.Identity.Core.EmailConfirmation.Abstractions;
using Sporeo.Identity.Core.Passwords.Abstractions;
using Sporeo.Identity.Infrastructure.Accounts.Messaging;
using Sporeo.Identity.Infrastructure.Configuration;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;
using Sporeo.Identity.Infrastructure.Profiles;
using Sporeo.Identity.Infrastructure.Profiles.Messaging;

namespace Sporeo.Identity.Infrastructure.Tests;

public sealed class DatabaseInitializationRegistrationTests
{
    // The migrator registers only AddPersistence, AddDatabaseSeed and the bus without consumers, and Development
    // validates every registration on build. A registration needing something outside it would stop the migrator
    // before it migrates anything.
    [Fact]
    public void MigrateComposition_ShouldResolveEveryRegistrationOnItsOwn()
    {
        var services = CreateMigrateComposition();

        var build = () => services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        build.Should().NotThrow();
    }

    // The consumers need MediatR, which the migrator does not have, so they must stay out of its bus.
    [Fact]
    public void MigrateComposition_ShouldNotRegisterConsumers()
    {
        var services = CreateMigrateComposition();

        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(UserRegisteredConsumer));
        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(UserDeletedConsumer));
        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(EmailConfirmationConsumer));
    }

    // The one-time account tokens and their Data Protection keys are for the API and the CLI only.
    [Fact]
    public void MigrateComposition_ShouldNotRegisterAccountTokens()
    {
        var services = CreateMigrateComposition();

        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(IPasswordResetService));
        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(IEmailConfirmationService));
    }

    // The seed belongs to the migrator alone: the API and the CLI neither read Identity:Seed nor run a seeder.
    [Fact]
    public void AddPersistence_ShouldNotRegisterTheSeed()
    {
        var configuration = CreateConfiguration();
        var services = CreateBaseServices().AddPersistence(configuration);

        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(IdentityDatabaseSeeder));
        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(TokenClientSeeder));
        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(IValidateOptions<IdentitySeedOptions>));
    }

    // The API composes the bus with the consumers, which resolve their handlers through MediatR, and the handlers
    // of the password reset, the account deletion and the e-mail confirmation need the account tokens and the e-mail
    // delivery.
    [Fact]
    public void ApiComposition_ShouldRegisterAndResolveTheConsumers()
    {
        var configuration = CreateConfiguration();
        var services = CreateBaseServices()
            .AddCore()
            .AddPersistence(configuration)
            .AddEventBus(configuration, bus =>
            {
                bus.AddProfileConsumers();
                bus.AddAccountConsumers();
            })
            .AddAccountTokens(configuration, CreateEnvironment())
            .AddEmail(configuration);

        var build = () => services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        build.Should().NotThrow();
        services.Should().Contain(descriptor => descriptor.ServiceType == typeof(UserRegisteredConsumer));
        services.Should().Contain(descriptor => descriptor.ServiceType == typeof(UserDeletedConsumer));
        services.Should().Contain(descriptor => descriptor.ServiceType == typeof(EmailConfirmationConsumer));
    }

    private static IServiceCollection CreateMigrateComposition()
    {
        var configuration = CreateConfiguration();

        return CreateBaseServices()
            .AddPersistence(configuration)
            .AddDatabaseSeed(configuration)
            .AddEventBus(configuration);
    }

    private static IServiceCollection CreateBaseServices() =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton(CreateEnvironment());

    private static IHostEnvironment CreateEnvironment()
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Development);
        return environment;
    }

    private static IConfiguration CreateConfiguration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = "Host=127.0.0.1;Database=identity;Username=postgres;Password=placeholder",
                ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672"
            })
            .Build();
}
