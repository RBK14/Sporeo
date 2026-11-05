using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.OpenApi.Transformers;
using Sporeo.BuildingBlocks.Api.Problems;

namespace Sporeo.BuildingBlocks.Api.OpenApi;

/// <summary>
/// The OpenAPI document of a module API, configured by <see cref="ApiDocumentationOptions"/>. The Scalar reference
/// lives in the gateway, which shows the documents of all the services.
/// </summary>
public static class OpenApiDocumentationExtensions
{
    /// <summary>
    /// The name of the OpenAPI document.
    /// </summary>
    public const string DocumentName = "v1";

    /// <summary>
    /// Registers the validated <see cref="ApiDocumentationOptions"/> the documentation transformers and
    /// <see cref="MapOpenApiDocumentation"/> read.
    /// </summary>
    /// <remarks>
    /// The module still calls <c>AddOpenApi</c> itself, with <see cref="AddDocumentationTransformers"/>:
    /// the OpenAPI source generator only adds the XML comments of the module and its contracts when that call
    /// is compiled in the module.
    /// </remarks>
    /// <example>
    /// <code>
    /// services.AddOpenApiDocumentation(configuration)
    ///     .AddOpenApi(OpenApiDocumentationExtensions.DocumentName, options => options.AddDocumentationTransformers(
    ///         ErrorCodeCatalog.Create("Location", typeof(Errors.Search))));
    /// </code>
    /// </example>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration holding the <c>ApiDocumentation</c> section.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddOpenApiDocumentation(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<ApiDocumentationOptions>()
            .Bind(configuration.GetSection(ApiDocumentationOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.Servers.All(server =>
                    Uri.TryCreate(server.Url, UriKind.Absolute, out var uri)
                    && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)),
                "ApiDocumentation:Servers entries require absolute HTTP(S) URLs.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Security.SchemeName),
                "ApiDocumentation:Security:SchemeName is required.")
            .ValidateOnStart();

        return services;
    }

    /// <summary>
    /// Adds the transformers that fill the document info and servers, describe the bearer security scheme,
    /// mark the operations that require authorization and publish the error codes of the service.
    /// </summary>
    /// <remarks>
    /// The problem schemas get the names of the service (<see cref="ErrorCodeCatalog.ProblemSchemaName"/> and the
    /// others), because their <c>code</c> is typed with the codes of that service: clients generated from several
    /// documents then get one problem type per service instead of colliding <c>ProblemDetails</c> types.
    /// </remarks>
    /// <param name="options">The OpenAPI options of the document.</param>
    /// <param name="errorCodes">The error codes of the service.</param>
    /// <returns>The same <paramref name="options"/> instance for chaining.</returns>
    public static OpenApiOptions AddDocumentationTransformers(this OpenApiOptions options, ErrorCodeCatalog errorCodes)
    {
        options.AddDocumentTransformer<ApiDocumentInfoTransformer>();
        options.AddDocumentTransformer<BearerSecuritySchemeDocumentTransformer>();
        options.AddOperationTransformer(new AuthorizationOperationTransformer(errorCodes));

        return options.AddErrorCodeSchemas(errorCodes);
    }

    /// <summary>
    /// Publishes the error codes of the service as the <c>{Service}ErrorCode</c> enum and names the problem schemas
    /// after the service, see <see cref="AddDocumentationTransformers"/>. The problem schema is in the document even
    /// when no operation references it.
    /// </summary>
    /// <param name="options">The OpenAPI options of the document.</param>
    /// <param name="errorCodes">The error codes of the service.</param>
    /// <returns>The same <paramref name="options"/> instance for chaining.</returns>
    public static OpenApiOptions AddErrorCodeSchemas(this OpenApiOptions options, ErrorCodeCatalog errorCodes)
    {
        var defaultReferenceId = options.CreateSchemaReferenceId;
        options.CreateSchemaReferenceId = typeInfo =>
            typeInfo.Type == typeof(ApiProblem) ? errorCodes.ProblemSchemaName
            : typeInfo.Type == typeof(ApiValidationProblem) ? errorCodes.ValidationProblemSchemaName
            : typeInfo.Type == typeof(FieldError) ? errorCodes.FieldErrorSchemaName
            : typeInfo.Type == typeof(ErrorCode) ? errorCodes.ErrorCodeSchemaName
            : defaultReferenceId(typeInfo);

        options.AddDocumentTransformer(new ErrorCodeDocumentTransformer(errorCodes));
        options.AddSchemaTransformer(new ErrorCodeSchemaTransformer(errorCodes));

        return options;
    }

    /// <summary>
    /// Maps the OpenAPI document at <c>/openapi/v1.json</c> when the documentation is enabled, by default only
    /// in Development. The gateway reads it for its Scalar reference.
    /// </summary>
    /// <param name="app">The application.</param>
    /// <returns>The same <paramref name="app"/> instance for chaining.</returns>
    public static WebApplication MapOpenApiDocumentation(this WebApplication app)
    {
        var settings = app.Services.GetRequiredService<IOptions<ApiDocumentationOptions>>().Value;
        var isExposed = settings.Enabled ?? app.Environment.IsDevelopment();

        if (!isExposed)
        {
            return app;
        }

        var openApi = app.MapOpenApi("/openapi/{documentName}.json")
            .ExcludeFromDescription();

        if (settings.RequireAuthorization)
        {
            openApi.RequireAuthorization();
        }

        return app;
    }
}
