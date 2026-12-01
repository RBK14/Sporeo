// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.BuildingBlocks.Api.Proxies;
using Sporeo.Identity.Api.Endpoints.Connect;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Identity.Api.RateLimiting;
using System.Reflection;

namespace Sporeo.Identity.Api;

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
                options => options.AddDocumentationTransformers(IdentityErrorCodes.Catalog)
                    .AddDocumentTransformer<OAuthErrorDocumentTransformer>());
        services.AddBuildingBlocksForwardedHeaders(configuration);
        services.AddIdentityRateLimiting(configuration);

        // The tokens are validated by the local OpenIddict validation (AddTokenValidation), not by JwtBearer.
        services.AddBuildingBlocksUserContext();
        services.AddBuildingBlocksAuthorization();

        return services;
    }
}
