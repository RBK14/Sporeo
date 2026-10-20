using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Sporeo.Identity.Core;
using Sporeo.Identity.Infrastructure.Profiles;
using Sporeo.Identity.Infrastructure.Profiles.Messaging;

namespace Sporeo.Identity.Infrastructure.Tests;

public sealed class DatabaseInitializationRegistrationTests
{
    // --migrate registers only AddDatabaseInitialization and the bus without consumers, and Development validates
    // every registration on build. A registration needing something outside it would stop the migration task before
    // it migrates anything.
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

    // The consumers need MediatR, which --migrate does not have, so they must stay out of its bus.
    [Fact]
    public void MigrateComposition_ShouldNotRegisterConsumers()
    {
        var services = CreateMigrateComposition();

        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(UserRegisteredConsumer));
    }

    // The API composes the bus with the consumers, which resolve their handlers through MediatR.
    [Fact]
    public void ApiComposition_ShouldRegisterAndResolveTheConsumers()
    {
        var configuration = CreateConfiguration();
        var services = CreateBaseServices()
            .AddCore()
            .AddDatabaseInitialization(configuration)
            .AddEventBus(configuration, bus => bus.AddProfileConsumers());

        var build = () => services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        build.Should().NotThrow();
        services.Should().Contain(descriptor => descriptor.ServiceType == typeof(UserRegisteredConsumer));
    }

    private static IServiceCollection CreateMigrateComposition()
    {
        var configuration = CreateConfiguration();

        return CreateBaseServices()
            .AddDatabaseInitialization(configuration)
            .AddEventBus(configuration);
    }

    private static IServiceCollection CreateBaseServices() =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton(Substitute.For<IHostEnvironment>());

    private static IConfiguration CreateConfiguration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = "Server=localhost;Database=Identity;Trusted_Connection=True",
                ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672"
            })
            .Build();
}
