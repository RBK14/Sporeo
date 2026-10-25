namespace Sporeo.Gateway.Errors;

/// <summary>
/// Writes the gateway's own errors as ProblemDetails, like the services and the status code pages do.
/// </summary>
internal static class GatewayProblems
{
    /// <summary>
    /// Answers <paramref name="context"/> with <paramref name="statusCode"/> and a ProblemDetails body. The body
    /// carries only the status and its title; the cause is logged by the component that failed.
    /// </summary>
    public static async Task WriteAsync(HttpContext context, int statusCode)
    {
        context.Response.StatusCode = statusCode;

        var problemDetails = context.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = statusCode }
        });
    }
}
