// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
        services.AddOpenApiDocumentation(configuration)
            .AddOpenApi(
                OpenApiDocumentationExtensions.DocumentName,
                options => options.AddDocumentationTransformers(LocationErrorCodes.Catalog));
        services.AddBuildingBlocksForwardedHeaders(configuration);
        services.AddSearchRateLimiting(configuration);

        return services;
    }
}
