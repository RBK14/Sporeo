using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Infrastructure.Caching;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Abstractions;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Infrastructure.Integration;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Worker;
using Sporeo.Fixtures.Worker.Configuration;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Infrastructure;
using Sporeo.Location.Infrastructure.Providers.Nominatim;

namespace Sporeo.Fixtures.Worker.Tests.Composition;

public sealed class WorkerDependencyInjectionTests
{
    [Fact]
    public void ServiceProvider_WithValidateScopesAndValidateOnBuild_ShouldComposeSuccessfully()
    {
        using var host = CreateHost();

        using var scope = host.Services.CreateScope();
        var services = scope.ServiceProvider;

        services.GetRequiredService<ISender>().Should().NotBeNull();
        services.GetRequiredService<IGeocodingService>().Should().NotBeNull();
        services.GetRequiredService<ICacheService>().Should().NotBeNull();
        services.GetRequiredService<IGeocodingRateLimiter>().Should().NotBeNull();
        services.GetRequiredService<IExternalProviderGateway>().Should().NotBeNull();
        services.GetRequiredService<IExternalProviderIdResolver>().Should().NotBeNull();
        services.GetRequiredService<IOutboxProcessor>().Should().NotBeNull();
        services.GetRequiredService<IOptions<WorkerOptions>>().Value.DispatcherCron.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void WorkerOptions_WithInvalidCron_ShouldFailValidation()
    {
        using var host = CreateHost(values =>
        {
            values["Worker:DispatcherCron"] = "not-a-cron";
        });

        var act = () => _ = host.Services.GetRequiredService<IOptions<WorkerOptions>>().Value;

        act.Should().Throw<OptionsValidationException>()
            .Which.Message.Should().Contain(nameof(WorkerOptions.DispatcherCron));
    }

    private static IHost CreateHost(Action<Dictionary<string, string?>>? configure = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:fixtures-db"] = "Server=127.0.0.1,1433;Database=fixtures;User ID=sa;Password=placeholder;TrustServerCertificate=true",
            ["ConnectionStrings:quartz-db"] = "Server=127.0.0.1,1433;Database=quartz;User ID=sa;Password=placeholder;TrustServerCertificate=true",
            ["ConnectionStrings:redis"] = "localhost:6379",
            ["Worker:DispatcherCron"] = "0 30 * * * ?",
            ["Worker:LongTermSyncCron"] = "0 0 3 * * ?",
            ["ExternalProviders:TheSportsDb:BaseUrl"] = "https://www.thesportsdb.com/api/v1/json",
            ["ExternalProviders:TheSportsDb:ApiKey"] = "test-api-key",
            ["Geocoding:Nominatim:BaseUrl"] = "https://nominatim.openstreetmap.org",
            ["Geocoding:Nominatim:UserAgent"] = "Sporeo/1.0 (fixtures-worker; contact@sporeo.app)",
            ["Geocoding:Nominatim:MinRequestInterval"] = "00:00:01",
            ["Geocoding:Nominatim:FoundCacheTtl"] = "90.00:00:00",
            ["Geocoding:Nominatim:MissCacheTtl"] = "30.00:00:00"
        };

        configure?.Invoke(values);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddConfiguration(configuration);
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        }));

        builder.Services.AddWorkerConfiguration(builder.Configuration);
        builder.Services.AddApplication();
        builder.Services.AddPersistence(builder.Configuration);
        builder.Services.AddBuildingBlocksCaching(builder.Configuration, "fixtures-cache_");
        builder.Services.AddBuildingBlocksMessaging();
        builder.Services.AddExternalFixtures(builder.Configuration);
        builder.Services.AddGeocoding(builder.Configuration);
        builder.Services.AddWorkerServices(builder.Configuration);

        return builder.Build();
    }
}
