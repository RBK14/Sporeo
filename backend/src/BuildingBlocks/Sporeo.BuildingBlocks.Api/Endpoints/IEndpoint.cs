// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Routing;

namespace Sporeo.BuildingBlocks.Api.Endpoints;

/// <summary>
/// A group of minimal API endpoints, discovered by <see cref="EndpointExtensions.AddEndpoints"/>.
/// </summary>
public interface IEndpoint
{
    /// <summary>
    /// Maps the endpoints of this group.
    /// </summary>
    /// <param name="app">The route builder to map the endpoints on.</param>
    void MapEndpoint(IEndpointRouteBuilder app);
}
