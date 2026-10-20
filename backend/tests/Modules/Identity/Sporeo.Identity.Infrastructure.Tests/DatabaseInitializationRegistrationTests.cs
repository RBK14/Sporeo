using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;

namespace Sporeo.Identity.Infrastructure.Tests;

public sealed class DatabaseInitializationRegistrationTests
{
    // --migrate registers only AddDatabaseInitialization, the bus with its consumers included, and Development
    // validates every registration on build. A consumer needing something outside it, such as MediatR, would stop
    // the migration task before it migrates anything.
    [Fact]
    public void AddDatabaseInitialization_ShouldResolveEveryRegistrationOnItsOwn()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = "Server=localhost;Database=Identity;Trusted_Connection=True",
                ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672"
            })
            .Build();

        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(Substitute.For<IHostEnvironment>())
            .AddDatabaseInitialization(configuration);

        var build = () => services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        build.Should().NotThrow();
    }
}
