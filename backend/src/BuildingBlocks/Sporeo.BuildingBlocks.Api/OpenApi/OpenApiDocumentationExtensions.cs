using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using Sporeo.BuildingBlocks.Api.OpenApi.Transformers;

namespace Sporeo.BuildingBlocks.Api.OpenApi;

/// <summary>
/// The OpenAPI document and the Scalar reference of a module API, configured by <see cref="ApiDocumentationOptions"/>.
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
    ///     .AddOpenApi(OpenApiDocumentationExtensions.DocumentName, options => options.AddDocumentationTransformers());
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
    /// Adds the transformers that fill the document info and servers, describe the bearer security scheme
    /// and mark the operations that require authorization.
    /// </summary>
    /// <param name="options">The OpenAPI options of the document.</param>
    /// <returns>The same <paramref name="options"/> instance for chaining.</returns>
    public static OpenApiOptions AddDocumentationTransformers(this OpenApiOptions options)
    {
        options.AddDocumentTransformer<ApiDocumentInfoTransformer>();
        options.AddDocumentTransformer<BearerSecuritySchemeDocumentTransformer>();
        options.AddOperationTransformer<AuthorizationOperationTransformer>();

        return options;
    }

    /// <summary>
    /// Maps the OpenAPI document at <c>/openapi/v1.json</c> and the Scalar reference at <c>/scalar/v1</c>
    /// when the documentation is enabled, by default only in Development.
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

        var scalar = app.MapScalarApiReference("/scalar", options =>
            {
                options
                    .WithTitle(settings.Title)
                    .AddDocument(DocumentName)
                    .AddPreferredSecuritySchemes(settings.Security.SchemeName);
            })
            .ExcludeFromDescription();

        if (settings.RequireAuthorization)
        {
            openApi.RequireAuthorization();
            scalar.RequireAuthorization();
        }

        return app;
    }
}
