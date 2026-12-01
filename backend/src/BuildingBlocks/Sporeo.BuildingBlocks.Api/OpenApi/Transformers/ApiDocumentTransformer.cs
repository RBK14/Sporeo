// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Sporeo.BuildingBlocks.Api.OpenApi.Transformers;

/// <summary>
/// Fills the info and the servers of the document from <see cref="ApiDocumentationOptions"/> and describes the bearer
/// security scheme the protected operations reference.
/// </summary>
internal sealed class ApiDocumentTransformer(
    IOptions<ApiDocumentationOptions> options) : IOpenApiDocumentTransformer
{
    private const string BearerFormat = "JWT";

    private const string SecuritySchemeDescription =
        "JWT Bearer token issued by the Sporeo Identity service. " +
        "Paste the access token without the 'Bearer ' prefix.";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;

        ApplyInfo(document, settings);
        ApplyServers(document, settings);
        AddSecurityScheme(document);

        return Task.CompletedTask;
    }

    private static void ApplyInfo(OpenApiDocument document, ApiDocumentationOptions settings)
    {
        document.Info ??= new OpenApiInfo();
        document.Info.Title = settings.Title;

        if (!string.IsNullOrWhiteSpace(settings.Description))
        {
            document.Info.Description = settings.Description;
        }

        if (!string.IsNullOrWhiteSpace(settings.ContactName)
            || !string.IsNullOrWhiteSpace(settings.ContactEmail))
        {
            document.Info.Contact = new OpenApiContact
            {
                Name = settings.ContactName,
                Email = settings.ContactEmail
            };
        }

        if (!string.IsNullOrWhiteSpace(settings.LicenseName))
        {
            document.Info.License = new OpenApiLicense
            {
                Name = settings.LicenseName
            };
        }
    }

    private static void ApplyServers(OpenApiDocument document, ApiDocumentationOptions settings)
    {
        if (settings.Servers.Count == 0)
        {
            return;
        }

        document.Servers = settings.Servers
            .Select(server => new OpenApiServer
            {
                Url = server.Url,
                Description = server.Description
            })
            .ToList();
    }

    private static void AddSecurityScheme(OpenApiDocument document)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes[OpenApiDocumentationExtensions.SecuritySchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            In = ParameterLocation.Header,
            BearerFormat = BearerFormat,
            Description = SecuritySchemeDescription
        };
    }
}
