using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.Gateway.Errors;

namespace Sporeo.Gateway.ApiReference;

/// <summary>
/// The OpenAPI document of the gateway itself, at <c>/openapi/gateway.json</c>. It has no operations, the services
/// describe them, only the problem the gateway answers itself and its error codes (<see cref="GatewayErrors"/>), so
/// clients generate the types of the codes from it like from the documents of the services.
/// </summary>
internal static class GatewayOpenApiExtensions
{
    /// <summary>
    /// The name of the document in its path.
    /// </summary>
    public const string DocumentName = "gateway";

    /// <summary>
    /// The title of the document in the reference.
    /// </summary>
    public const string DocumentTitle = "Gateway";

    /// <summary>
    /// Registers the document of the gateway.
    /// </summary>
    public static IServiceCollection AddGatewayOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(DocumentName, options =>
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

    /// <summary>
    /// Maps the document of the gateway when the reference is exposed, next to the routes of the documents of the
    /// services, which the constraint of the path leaves to YARP.
    /// </summary>
    public static WebApplication MapGatewayOpenApi(this WebApplication app)
    {
        var settings = app.Services.GetRequiredService<IOptions<ApiReferenceOptions>>().Value;

        if (!settings.IsExposed(app.Environment))
        {
            return app;
        }

        var openApi = app.MapOpenApi($"/openapi/{{documentName:regex(^{DocumentName}$)}}.json")
            .ExcludeFromDescription();

        if (settings.RequireAuthorization)
        {
            openApi.RequireAuthorization();
        }

        return app;
    }
}
