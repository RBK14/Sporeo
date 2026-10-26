using Microsoft.AspNetCore.Builder;

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// The middleware that gives every error response of a module API a ProblemDetails body.
/// </summary>
public static class ProblemResponsesExtensions
{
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
