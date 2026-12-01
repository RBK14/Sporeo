// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Infrastructure.Http;

/// <summary>
/// Describes where <see cref="ApiKeyHandler"/> puts the API key in an outgoing request.
/// </summary>
public sealed record ApiKeyPlacement
{
    /// <summary>
    /// The placeholder <see cref="PathPlaceholder"/> replaces by default.
    /// </summary>
    public const string DefaultPathPlaceholder = "[API_KEY]";

    private ApiKeyPlacement(ApiKeyLocation location, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Location = location;
        Name = name;
    }

    /// <summary>
    /// Gets the part of the request that carries the key.
    /// </summary>
    public ApiKeyLocation Location { get; }

    /// <summary>
    /// Gets the path placeholder, query parameter name or header name, depending on <see cref="Location"/>.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Replaces a placeholder in the request path with the key, for providers that expect it as a path segment.
    /// </summary>
    /// <param name="placeholder">The placeholder text present in the path.</param>
    /// <returns>The placement.</returns>
    public static ApiKeyPlacement PathPlaceholder(string placeholder = DefaultPathPlaceholder) =>
        new(ApiKeyLocation.PathPlaceholder, placeholder);

    /// <summary>
    /// Sets the key as a query parameter, replacing any value the request already carries under that name.
    /// </summary>
    /// <param name="name">The query parameter name, for example <c>key</c>.</param>
    /// <returns>The placement.</returns>
    public static ApiKeyPlacement QueryParameter(string name) =>
        new(ApiKeyLocation.QueryParameter, name);

    /// <summary>
    /// Sets the key as a request header, replacing any value the request already carries under that name.
    /// </summary>
    /// <param name="name">The header name, for example <c>X-Api-Key</c>.</param>
    /// <returns>The placement.</returns>
    public static ApiKeyPlacement Header(string name) =>
        new(ApiKeyLocation.Header, name);
}

/// <summary>
/// The part of an HTTP request that carries an API key.
/// </summary>
public enum ApiKeyLocation
{
    /// <summary>
    /// A placeholder segment in the request path.
    /// </summary>
    PathPlaceholder,

    /// <summary>
    /// A query string parameter.
    /// </summary>
    QueryParameter,

    /// <summary>
    /// A request header.
    /// </summary>
    Header
}
