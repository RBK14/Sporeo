// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// Describes the error responses of an endpoint with the problem types of the Sporeo APIs, in place of
/// <c>ProducesProblem</c> and <c>ProducesValidationProblem</c>, whose types have no error code.
/// </summary>
public static class ProblemEndpointConventionExtensions
{
    private const string ProblemContentType = "application/problem+json";

    /// <summary>
    /// Adds a <paramref name="statusCode"/> response with an <see cref="ApiProblem"/> body.
    /// </summary>
    /// <typeparam name="TBuilder">The type of the endpoint convention builder.</typeparam>
    /// <param name="builder">The endpoint convention builder.</param>
    /// <param name="statusCode">The status code of the response.</param>
    /// <returns>The same <paramref name="builder"/> instance for chaining.</returns>
    public static TBuilder ProducesApiProblem<TBuilder>(this TBuilder builder, int statusCode)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new ProducesResponseTypeMetadata(statusCode, typeof(ApiProblem), [ProblemContentType]));

    /// <summary>
    /// Adds a 400 response with an <see cref="ApiValidationProblem"/> body.
    /// </summary>
    /// <typeparam name="TBuilder">The type of the endpoint convention builder.</typeparam>
    /// <param name="builder">The endpoint convention builder.</param>
    /// <returns>The same <paramref name="builder"/> instance for chaining.</returns>
    public static TBuilder ProducesApiValidationProblem<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new ProducesResponseTypeMetadata(
            StatusCodes.Status400BadRequest,
            typeof(ApiValidationProblem),
            [ProblemContentType]));
}
