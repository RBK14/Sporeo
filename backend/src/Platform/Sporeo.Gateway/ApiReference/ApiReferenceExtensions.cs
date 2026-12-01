// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.Gateway.Errors;
using Yarp.ReverseProxy.Configuration;

namespace Sporeo.Gateway.ApiReference;

/// <summary>
/// One Scalar reference for all the services: the gateway reads the OpenAPI document of each service through its
/// cluster, and the requests sent from Scalar go through the gateway and its policies, the servers of the documents
/// being the gateway (<c>ApiDocumentation:Servers</c> of the services). The gateway also serves its own document, at
/// <c>/openapi/gateway.json</c>: it has no operations, the services describe them, only the problem the gateway
/// answers itself and its error codes (<see cref="GatewayErrors"/>), so clients generate the types of the codes from
/// it like from the documents of the services.
/// </summary>
internal static class ApiReferenceExtensions
{
    /// <summary>
    /// The name of the document of the gateway in its path.
    /// </summary>
    public const string GatewayDocumentName = "gateway";

    private const string GatewayDocumentTitle = "Gateway";

    private const string ReferenceTitle = "Sporeo API";

    /// <summary>
    /// Registers the validated <see cref="ApiReferenceOptions"/>, the routes of the documents of the services and the
    /// document of the gateway.
    /// </summary>
    public static IReverseProxyBuilder AddApiReference(this IReverseProxyBuilder proxy, IConfiguration configuration)
    {
        proxy.Services.AddOptions<ApiReferenceOptions>()
            .Bind(configuration.GetSection(ApiReferenceOptions.SectionName))
            .ValidateOnStart();
        proxy.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<ApiReferenceOptions>, ApiReferenceOptionsValidator>());

        // YARP merges the routes of every provider, so these routes use the clusters of the ReverseProxy section. The
        // documents are fixed for the life of the host, so the provider's change token never fires.
        proxy.Services.AddSingleton<IProxyConfigProvider>(sp => new InMemoryConfigProvider(
            CreateRoutes(
                sp.GetRequiredService<IOptions<ApiReferenceOptions>>().Value,
                sp.GetRequiredService<IHostEnvironment>()),
            []));

        proxy.Services.AddOpenApi(GatewayDocumentName, options =>
        {
            // The endpoints of the gateway (health, reference) are not part of the API.
            options.ShouldInclude = _ => false;
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Sporeo Gateway",
                    Version = "v1",
                    Description = "The errors the gateway answers itself, before a request reaches a service. " +
                        "The responses of the services pass through unchanged and are described by their documents."
                };
                return Task.CompletedTask;
            });
            options.AddErrorCodeSchemas(GatewayErrors.Catalog);
        });

        return proxy;
    }

    /// <summary>
    /// Maps the Scalar reference at <c>/scalar</c> and the document of the gateway when the reference is exposed, by
    /// default only in Development. The document sits next to the routes of the documents of the services, which the
    /// constraint of its path leaves to YARP.
    /// </summary>
    public static WebApplication MapApiReference(this WebApplication app)
    {
        var settings = app.Services.GetRequiredService<IOptions<ApiReferenceOptions>>().Value;

        if (!settings.IsExposed(app.Environment))
        {
            return app;
        }

        var reference = app.MapGroup(string.Empty);

        if (settings.RequireAuthorization)
        {
            reference.RequireAuthorization();
        }

        reference.MapScalarApiReference("/scalar", options =>
        {
            options
                .WithTitle(ReferenceTitle)
                .AddPreferredSecuritySchemes(OpenApiDocumentationExtensions.SecuritySchemeName);

            // The default route pattern of the documents, /openapi/{documentName}.json, is the path of their routes.
            foreach (var document in settings.Documents)
            {
                options.AddDocument(document.Name, document.Title);
            }

            // The gateway serves its own document, with the errors it answers itself.
            options.AddDocument(GatewayDocumentName, GatewayDocumentTitle);
        });

        reference.MapOpenApi($"/openapi/{{documentName:regex(^{GatewayDocumentName}$)}}.json");

        return app;
    }

    /// <summary>
    /// Adds a route per document of <see cref="ApiReferenceOptions"/> to the routes of the <c>ReverseProxy</c> section:
    /// <c>/openapi/{name}.json</c> leads to <c>/openapi/v1.json</c> of the document's cluster. The routes exist only
    /// while the reference is exposed, so otherwise the paths answer the gateway's own 404 and reach no service.
    /// </summary>
    private static IReadOnlyList<RouteConfig> CreateRoutes(ApiReferenceOptions options, IHostEnvironment environment)
    {
        if (!options.IsExposed(environment))
        {
            return [];
        }

        // "default" asks for any authenticated user.
        var policy = options.RequireAuthorization ? "default" : "anonymous";

        return options.Documents
            .Select(document => new RouteConfig
            {
                RouteId = $"{document.Name}-openapi",
                ClusterId = document.ClusterId,
                AuthorizationPolicy = policy,
                Match = new RouteMatch { Path = DocumentPath(document.Name) },
                Transforms =
                [
                    new Dictionary<string, string>
                    {
                        ["PathSet"] = DocumentPath(OpenApiDocumentationExtensions.DocumentName)
                    }
                ]
            })
            .ToArray();
    }

    // The path the gateway serves a document at, the default route pattern of the Scalar documents.
    private static string DocumentPath(string documentName) => $"/openapi/{documentName}.json";
}
