using Mapster;
using MapsterMapper;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.BuildingBlocks.Api.Proxies;
using Sporeo.Location.Api.Extensions;
using Sporeo.Location.Api.RateLimiting;
using System.Reflection;

namespace Sporeo.Location.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddEndpoints(Assembly.GetExecutingAssembly());
        services.AddMappings();
        services.AddOpenApiDocumentation(configuration)
            .AddOpenApi(
                OpenApiDocumentationExtensions.DocumentName,
                options => options.AddDocumentationTransformers(LocationErrorCodes.Catalog));
        services.AddBuildingBlocksForwardedHeaders(configuration);
        services.AddSearchRateLimiting(configuration);

        return services;
    }

    private static IServiceCollection AddMappings(this IServiceCollection services)
    {
        var config = TypeAdapterConfig.GlobalSettings;
        config.Scan(typeof(DependencyInjection).Assembly);

        services.AddSingleton(config);
        services.AddScoped<IMapper, ServiceMapper>();

        return services;
    }
}
