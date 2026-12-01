// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.BuildingBlocks.Api.OpenApi;

/// <summary>
/// Settings of the OpenAPI document, bound from the <c>ApiDocumentation</c> section.
/// </summary>
public sealed class ApiDocumentationOptions
{
    /// <summary>
    /// The configuration section the options are bound from.
    /// </summary>
    public const string SectionName = "ApiDocumentation";

    /// <summary>
    /// Whether the documentation is exposed. When not set, it is exposed only in Development.
    /// </summary>
    public bool? Enabled { get; init; }

    /// <summary>
    /// The title of the API, shown in the document and in the Scalar reference of the gateway.
    /// </summary>
    [Required]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// The description of the API.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// The name of the contact for the API.
    /// </summary>
    public string? ContactName { get; init; }

    /// <summary>
    /// The email address of the contact for the API.
    /// </summary>
    [EmailAddress]
    public string? ContactEmail { get; init; }

    /// <summary>
    /// The name of the license of the API.
    /// </summary>
    public string? LicenseName { get; init; }

    /// <summary>
    /// The servers listed in the document. When empty, the document keeps the servers it generates.
    /// </summary>
    public IReadOnlyList<ApiServerOptions> Servers { get; init; } = [];
}

/// <summary>
/// A server listed in the OpenAPI document.
/// </summary>
/// <remarks>
/// <c>ValidateDataAnnotations</c> does not validate the entries of <see cref="ApiDocumentationOptions.Servers"/>, so
/// <see cref="OpenApiDocumentationExtensions.AddOpenApiDocumentation"/> checks their URLs itself.
/// </remarks>
public sealed class ApiServerOptions
{
    /// <summary>
    /// The absolute HTTP(S) URL of the server.
    /// </summary>
    public string Url { get; init; } = string.Empty;

    /// <summary>
    /// The description of the server.
    /// </summary>
    public string? Description { get; init; }
}
