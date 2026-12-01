// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Gateway.ApiReference;

/// <summary>
/// The Scalar reference of the gateway and the OpenAPI documents of the services it shows, bound from the
/// <c>ApiReference</c> section.
/// </summary>
public sealed class ApiReferenceOptions
{
    /// <summary>
    /// The configuration section the options are bound from.
    /// </summary>
    public const string SectionName = "ApiReference";

    /// <summary>
    /// Gets whether the reference and the documents are exposed. When not set, they are exposed only in Development,
    /// like the documents of the services.
    /// </summary>
    public bool? Enabled { get; init; }

    /// <summary>
    /// Gets whether the reference and the documents require an authenticated user.
    /// </summary>
    public bool RequireAuthorization { get; init; }

    /// <summary>
    /// Gets the documents of the services, one per service.
    /// </summary>
    public ApiReferenceDocument[] Documents { get; init; } = [];

    /// <summary>
    /// Whether the reference is exposed in <paramref name="environment"/>.
    /// </summary>
    public bool IsExposed(IHostEnvironment environment) => Enabled ?? environment.IsDevelopment();
}

/// <summary>
/// The OpenAPI document of one service, served by the gateway at <c>/openapi/{Name}.json</c>.
/// </summary>
public sealed class ApiReferenceDocument
{
    /// <summary>
    /// Gets the name of the document in its path, e.g. <c>fixtures</c>.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Gets the title Scalar shows in its list of documents.
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Gets the cluster of the <c>ReverseProxy</c> section the document is read from.
    /// </summary>
    public string ClusterId { get; init; } = string.Empty;
}
