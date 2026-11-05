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
    /// Whether the document requires an authenticated user.
    /// </summary>
    public bool RequireAuthorization { get; init; }

    /// <summary>
    /// The title of the API, shown in the document and in the Scalar reference of the gateway.
    /// </summary>
    [Required]
    [MinLength(1)]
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
    /// The URL of the contact for the API.
    /// </summary>
    [Url]
    public string? ContactUrl { get; init; }

    /// <summary>
    /// The name of the license of the API.
    /// </summary>
    public string? LicenseName { get; init; }

    /// <summary>
    /// The URL of the license of the API.
    /// </summary>
    [Url]
    public string? LicenseUrl { get; init; }

    /// <summary>
    /// The servers listed in the document. When empty, the document keeps the servers it generates.
    /// </summary>
    public IReadOnlyList<ApiServerOptions> Servers { get; init; } = [];

    /// <summary>
    /// The bearer security scheme of the API.
    /// </summary>
    [Required]
    public SecurityOptions Security { get; init; } = new();
}

/// <summary>
/// A server listed in the OpenAPI document.
/// </summary>
public sealed class ApiServerOptions
{
    /// <summary>
    /// The absolute HTTP(S) URL of the server.
    /// </summary>
    [Required]
    [Url]
    public string Url { get; init; } = string.Empty;

    /// <summary>
    /// The description of the server.
    /// </summary>
    public string? Description { get; init; }
}

/// <summary>
/// The bearer security scheme described in the OpenAPI document.
/// </summary>
public sealed class SecurityOptions
{
    /// <summary>
    /// The default name of the scheme, also the one the Scalar reference of the gateway prefers.
    /// </summary>
    public const string DefaultSchemeName = "BearerAuth";

    /// <summary>
    /// The name the scheme is registered under and referenced by protected operations.
    /// </summary>
    [Required]
    [MinLength(1)]
    public string SchemeName { get; init; } = DefaultSchemeName;

    /// <summary>
    /// The format of the bearer token.
    /// </summary>
    [Required]
    [MinLength(1)]
    public string BearerFormat { get; init; } = "JWT";

    /// <summary>
    /// The description of the scheme.
    /// </summary>
    public string? Description { get; init; } =
        "JWT Bearer token issued by the Sporeo Identity service. " +
        "Paste the access token without the 'Bearer ' prefix.";
}
