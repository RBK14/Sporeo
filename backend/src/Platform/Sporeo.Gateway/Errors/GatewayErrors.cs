// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Gateway.Errors;

/// <summary>
/// Defines the stable error codes of the errors the gateway answers itself. The responses of the services pass through
/// unchanged, with the codes of each service; these tell a client that the request did not reach a service, e.g. a 429
/// of the gateway limits from a 429 of a limit of a service.
/// </summary>
public static class GatewayErrors
{
    /// <summary>
    /// Errors of routing and forwarding.
    /// </summary>
    public static class Gateway
    {
        /// <summary>
        /// Returned when no route of the gateway matches the path.
        /// </summary>
        public static readonly Error RouteNotFound = new(
            "Gateway.RouteNotFound",
            "No route of the gateway matches the request path.");

        /// <summary>
        /// Returned when the request body is larger than the gateway accepts.
        /// </summary>
        public static readonly Error PayloadTooLarge = new(
            "Gateway.PayloadTooLarge",
            "The request body is larger than the gateway accepts.");

        /// <summary>
        /// Returned when the service cannot be reached or its response cannot be read.
        /// </summary>
        public static readonly Error BadGateway = new(
            "Gateway.BadGateway",
            "The service could not be reached.");

        /// <summary>
        /// Returned when the service has no healthy instance.
        /// </summary>
        public static readonly Error ServiceUnavailable = new(
            "Gateway.ServiceUnavailable",
            "The service is temporarily unavailable. Try again shortly.");

        /// <summary>
        /// Returned when the service does not answer in time.
        /// </summary>
        public static readonly Error Timeout = new(
            "Gateway.Timeout",
            "The service did not answer in time.");
    }

    /// <summary>
    /// Errors of the rate limits of the gateway.
    /// </summary>
    public static class RateLimit
    {
        /// <summary>
        /// Returned when a client sends more requests than the limits of the gateway allow.
        /// </summary>
        public static readonly Error Exceeded = new(
            "RateLimit.Exceeded",
            "Too many requests; try again later.");
    }

    /// <summary>
    /// The codes of the gateway as a catalog, with the codes every API shares. The document of the gateway publishes
    /// them as <c>GatewayErrorCode</c>.
    /// </summary>
    public static readonly ErrorCodeCatalog Catalog = ErrorCodeCatalog.Create("Gateway", typeof(GatewayErrors));

    /// <summary>
    /// Returns the error of a problem the gateway writes, by its status code: each status the gateway answers itself
    /// has one cause. 401 and 403 keep the shared codes, so a client reacts to them the same way whichever component
    /// refused the request.
    /// </summary>
    /// <param name="statusCode">The status code of the problem.</param>
    /// <returns>The error, or <see langword="null"/> for a status code below 400.</returns>
    public static Error? ForStatus(int statusCode) => statusCode switch
    {
        StatusCodes.Status404NotFound => Gateway.RouteNotFound,
        StatusCodes.Status413PayloadTooLarge => Gateway.PayloadTooLarge,
        StatusCodes.Status429TooManyRequests => RateLimit.Exceeded,
        StatusCodes.Status502BadGateway => Gateway.BadGateway,
        StatusCodes.Status503ServiceUnavailable => Gateway.ServiceUnavailable,
        StatusCodes.Status504GatewayTimeout => Gateway.Timeout,
        _ => ApiErrors.ForStatus(statusCode)
    };
}
