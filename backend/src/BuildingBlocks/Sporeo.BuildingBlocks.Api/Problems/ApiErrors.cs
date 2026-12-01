// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Http;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// Defines the stable error codes of the problems that the framework writes in every module API: the status code
/// pages, the exception handler and the authentication and authorization middleware. Each service publishes them
/// with its own codes.
/// </summary>
public static class ApiErrors
{
    /// <summary>
    /// Errors of authentication and authorization.
    /// </summary>
    public static class Auth
    {
        /// <summary>
        /// Returned when the request has no valid access token.
        /// </summary>
        public static readonly Error Unauthorized = new(
            "Auth.Unauthorized",
            "The request requires a valid access token.");

        /// <summary>
        /// Returned when the access token does not allow the operation.
        /// </summary>
        public static readonly Error Forbidden = new(
            "Auth.Forbidden",
            "The access token does not allow this operation.");
    }

    /// <summary>
    /// Errors of requests the API cannot handle.
    /// </summary>
    public static class Request
    {
        /// <summary>
        /// Returned when the request cannot be read, for example a missing or unparsable parameter.
        /// </summary>
        public static readonly Error Invalid = new(
            "Request.Invalid",
            "The request is invalid.");

        /// <summary>
        /// Returned when no endpoint matches the path.
        /// </summary>
        public static readonly Error NotFound = new(
            "Request.NotFound",
            "No resource matches the request path.");

        /// <summary>
        /// Returned when the endpoint does not accept the HTTP method.
        /// </summary>
        public static readonly Error MethodNotAllowed = new(
            "Request.MethodNotAllowed",
            "The HTTP method is not allowed for this resource.");

        /// <summary>
        /// Returned when the request body is larger than allowed.
        /// </summary>
        public static readonly Error TooLarge = new(
            "Request.TooLarge",
            "The request body is too large.");

        /// <summary>
        /// Returned when the request body has a media type the endpoint does not accept.
        /// </summary>
        public static readonly Error UnsupportedMediaType = new(
            "Request.UnsupportedMediaType",
            "The media type of the request body is not supported.");

        /// <summary>
        /// Returned when a client sends more requests than a limit allows.
        /// </summary>
        public static readonly Error TooManyRequests = new(
            "Request.TooManyRequests",
            "Too many requests; try again later.");
    }

    /// <summary>
    /// Errors of the service itself.
    /// </summary>
    public static class Server
    {
        /// <summary>
        /// Returned when the request fails because of an unexpected error of the service.
        /// </summary>
        public static readonly Error Unexpected = new(
            "Server.Unexpected",
            "An unexpected error occurred while processing the request.");
    }

    /// <summary>
    /// Returns the error that describes a problem written without a code, by its status code. A 4xx or 5xx status
    /// without its own error falls back to <see cref="Request.Invalid"/> or <see cref="Server.Unexpected"/>.
    /// </summary>
    /// <param name="statusCode">The status code of the problem.</param>
    /// <returns>The error, or <see langword="null"/> for a status code below 400.</returns>
    public static Error? ForStatus(int statusCode) => statusCode switch
    {
        StatusCodes.Status401Unauthorized => Auth.Unauthorized,
        StatusCodes.Status403Forbidden => Auth.Forbidden,
        StatusCodes.Status404NotFound => Request.NotFound,
        StatusCodes.Status405MethodNotAllowed => Request.MethodNotAllowed,
        StatusCodes.Status413PayloadTooLarge => Request.TooLarge,
        StatusCodes.Status415UnsupportedMediaType => Request.UnsupportedMediaType,
        StatusCodes.Status429TooManyRequests => Request.TooManyRequests,
        >= 400 and < 500 => Request.Invalid,
        >= 500 => Server.Unexpected,
        _ => null
    };
}
