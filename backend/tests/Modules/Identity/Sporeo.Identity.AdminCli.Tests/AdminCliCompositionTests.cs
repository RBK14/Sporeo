// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using OpenIddict.Server;
using Sporeo.Identity.AdminCli;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.AdminCli.Tests;

public sealed class AdminCliCompositionTests
{
    // Development validates every registration on build, so a handler needing something outside the CLI composition
    // would stop every command before it runs.
    [Fact]
    public void AddAdminCli_ShouldResolveEveryRegistrationOnItsOwn()
    {
        var services = CreateComposition();

        var build = () => services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        build.Should().NotThrow();
    }

    // The CLI issues no tokens and consumes no messages: the token server and the consumers stay out.
    [Fact]
    public void AddAdminCli_ShouldRegisterNeitherTheTokenServerNorConsumers()
    {
        var services = CreateComposition();

        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(IConfigureOptions<OpenIddictServerOptions>));
        // MassTransit registers each consumer under its own type.
        services.Should().NotContain(descriptor => typeof(IConsumer).IsAssignableFrom(descriptor.ServiceType));
    }

    // The migrator alone seeds the database, so the CLI neither reads Identity:Seed nor runs a seeder.
    [Fact]
    public void AddAdminCli_ShouldNotRegisterTheSeed()
    {
        var services = CreateComposition();

        services.Should().NotContain(descriptor => descriptor.ServiceType == typeof(IValidateOptions<IdentitySeedOptions>));
        services.Should().NotContain(descriptor => descriptor.ServiceType.Name.EndsWith("Seeder", StringComparison.Ordinal));
    }

    private static IServiceCollection CreateComposition()
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Development);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = "Host=127.0.0.1;Database=identity;Username=postgres;Password=placeholder",
                ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672"
            })
            .Build();

        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(environment);

        return services.AddAdminCli(configuration, environment);
    }
}
