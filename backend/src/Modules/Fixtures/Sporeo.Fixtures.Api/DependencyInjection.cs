// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Mapster;
using MapsterMapper;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.OpenApi;
using System.Reflection;
using Sporeo.Fixtures.Api.Extensions;

namespace Sporeo.Fixtures.Api;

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
                options => options.AddDocumentationTransformers(FixturesErrorCodes.Catalog));
        // The admin endpoints require an access token of the Identity service with the Admin role.
        services.AddBuildingBlocksJwtAuthentication(configuration)
            .AddBuildingBlocksUserContext();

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
