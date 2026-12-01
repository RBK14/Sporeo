// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Gateway.Errors;

/// <summary>
/// Writes the gateway's own errors as ProblemDetails, like the services and the status code pages do.
/// </summary>
internal static class GatewayProblems
{
    /// <summary>
    /// Answers <paramref name="context"/> with <paramref name="statusCode"/> and, when the client accepts JSON,
    /// a ProblemDetails body with the status, its title and the code of the gateway for the status
    /// (<see cref="GatewayErrors.ForStatus"/>). A client that accepts no JSON gets the status
    /// alone, which the status code pages describe in plain text outside the proxy pipeline. The cause is logged by
    /// the component that failed, or by <see cref="GatewayLog"/> for a timeout.
    /// </summary>
    public static async Task WriteAsync(HttpContext context, int statusCode)
    {
        context.Response.StatusCode = statusCode;

        var problemDetails = context.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = statusCode }
        });
    }
}
