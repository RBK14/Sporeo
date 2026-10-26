using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using Yarp.ReverseProxy.Configuration;

namespace Sporeo.Gateway.ApiReference;

/// <summary>
/// One Scalar reference for all the services: the gateway reads the OpenAPI document of each service through its
/// cluster, and the requests sent from Scalar go through the gateway and its policies, the servers of the documents
/// being the gateway (<c>ApiDocumentation:Servers</c> of the services).
/// </summary>
internal static class ApiReferenceExtensions
{
    /// <summary>
    /// Registers the validated <see cref="ApiReferenceOptions"/> and the routes of the documents.
    /// </summary>
    public static IReverseProxyBuilder AddApiReference(this IReverseProxyBuilder proxy, IConfiguration configuration)
    {
        proxy.Services.AddOptions<ApiReferenceOptions>()
            .Bind(configuration.GetSection(ApiReferenceOptions.SectionName))
            .ValidateOnStart();
        proxy.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<ApiReferenceOptions>, ApiReferenceOptionsValidator>());

        // YARP merges the routes of every provider, so these routes use the clusters of the ReverseProxy section.
        proxy.Services.AddSingleton<IProxyConfigProvider, ApiReferenceProxyConfigProvider>();

        return proxy;
    }

    /// <summary>
    /// Maps the Scalar reference at <c>/scalar</c> when the reference is exposed, by default only in Development.
    /// </summary>
    public static WebApplication MapApiReference(this WebApplication app)
    {
        var settings = app.Services.GetRequiredService<IOptions<ApiReferenceOptions>>().Value;

        if (!settings.IsExposed(app.Environment))
        {
            return app;
        }

        var scalar = app.MapScalarApiReference("/scalar", options =>
            {
                options
                    .WithTitle(settings.Title)
                    .AddPreferredSecuritySchemes(settings.SecuritySchemeName);

                // The default route pattern of the documents, /openapi/{documentName}.json, is the path of their routes.
                foreach (var document in settings.Documents)
                {
                    options.AddDocument(document.Name, document.Title);
                }

                // The gateway serves its own document, with the errors it answers itself.
                options.AddDocument(GatewayOpenApiExtensions.DocumentName, GatewayOpenApiExtensions.DocumentTitle);
            })
            .ExcludeFromDescription();

        if (settings.RequireAuthorization)
        {
            scalar.RequireAuthorization();
        }

        return app;
    }
}
