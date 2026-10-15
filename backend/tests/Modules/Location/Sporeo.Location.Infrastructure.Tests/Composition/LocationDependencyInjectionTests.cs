using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Messaging.EventBus;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.EventBus.Configuration;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Infrastructure.Persistence;

namespace Sporeo.Location.Infrastructure.Tests.Composition;

public sealed class LocationDependencyInjectionTests
{
    [Fact]
    public async Task ServiceProvider_WithValidateScopesAndValidateOnBuild_ShouldComposeSuccessfully()
    {
        // Mirrors the registrations of the Location API host; the bus is composed but never started.
        await using var provider = CreateServices().BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });

        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;

        services.GetRequiredService<IGeocodingService>().Should().NotBeNull();
        services.GetRequiredService<LocationDbContext>().Should().NotBeNull();
        services.GetRequiredService<IEventBus>().Should().NotBeNull();
        services.GetRequiredService<IOptions<EventBusRetryOptions>>().Value.RedeliveryLimit.Should().BePositive();
    }

    [Fact]
    public async Task EventBusRetryOptions_WithMinimumAboveMaximum_ShouldFailValidation()
    {
        await using var provider = CreateServices(values =>
        {
            values["EventBus:Retry:RedeliveryMinInterval"] = "01:00:00";
            values["EventBus:Retry:RedeliveryMaxInterval"] = "00:01:00";
        }).BuildServiceProvider();

        var act = () => _ = provider.GetRequiredService<IOptions<EventBusRetryOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    private static IServiceCollection CreateServices(Action<Dictionary<string, string?>>? configure = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:location-db"] = "Server=127.0.0.1,1433;Database=Location;User ID=sa;Password=placeholder;TrustServerCertificate=true",
            ["ConnectionStrings:redis"] = "localhost:6379",
            ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672",
            ["Geocoding:Nominatim:BaseUrl"] = "https://nominatim.openstreetmap.org",
            ["Geocoding:Nominatim:UserAgent"] = "Sporeo/1.0 (location-tests; contact@sporeo.app)"
        };

        configure?.Invoke(values);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services
            .AddBuildingBlocksCaching(configuration, "location-cache_")
            .AddLocationInfrastructure(configuration)
            .AddLocationEventBus(configuration);

        return services;
    }
}
