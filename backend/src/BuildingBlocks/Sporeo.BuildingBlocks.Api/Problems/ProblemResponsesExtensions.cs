// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Exceptions;

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// The middleware that gives every error response of a module API a ProblemDetails body.
/// </summary>
public static class ProblemResponsesExtensions
{
    /// <summary>
    /// Registers what <see cref="UseProblemResponses"/> relies on: the coded ProblemDetails, the
    /// <see cref="GlobalExceptionHandler"/> and the throwing of binding failures.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddProblemResponses(this IServiceCollection services)
    {
        services.AddCodedProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        // Minimal APIs throw on binding failures only in Development by default and otherwise answer an empty 400.
        // Throwing everywhere sends them through GlobalExceptionHandler, so every environment returns the ProblemDetails.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

        return services;
    }

    /// <summary>
    /// Adds the exception handler and then the status code pages. Unhandled exceptions go to the registered
    /// <c>IExceptionHandler</c>, and every 4xx or 5xx response left without a body gets the ProblemDetails.
    /// </summary>
    /// <remarks>
    /// The authentication handlers and the authorization middleware answer 401 and 403 without a body, while the
    /// OpenAPI document describes them as ProblemDetails; the same holds for 404 and 405 of unknown routes. Responses
    /// that already have a body, such as the OAuth errors that OpenIddict writes on <c>/connect/*</c>, stay as they
    /// are. The host calls it in place of <c>app.UseExceptionHandler()</c> and needs
    /// <see cref="CodedProblemDetailsExtensions.AddCodedProblemDetails"/>, which gives these problems their codes.
    /// </remarks>
    /// <param name="app">The application builder.</param>
    /// <returns>The same <paramref name="app"/> instance for chaining.</returns>
    public static IApplicationBuilder UseProblemResponses(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        return app;
    }
}
