// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// The ProblemDetails of a Sporeo API, each with a stable error code.
/// </summary>
public static class CodedProblemDetailsExtensions
{
    /// <summary>
    /// The name of the problem extension that holds the error code.
    /// </summary>
    public const string CodeExtension = "code";

    /// <summary>
    /// Registers the ProblemDetails service and gives every problem written without a code the code of its status:
    /// the status code pages, the exception handler and the middleware write no code of their own. Problems that
    /// already have one, like those of <see cref="ProblemResults"/> and of the rate limiters, keep it.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="codeForStatus">
    /// Returns the error of a status code; <see cref="ApiErrors.ForStatus"/> when <see langword="null"/>.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddCodedProblemDetails(
        this IServiceCollection services,
        Func<int, Error?>? codeForStatus = null)
    {
        codeForStatus ??= ApiErrors.ForStatus;

        return services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var extensions = context.ProblemDetails.Extensions;
            if (extensions.ContainsKey(CodeExtension))
            {
                return;
            }

            var status = context.ProblemDetails.Status ?? context.HttpContext.Response.StatusCode;
            if (codeForStatus(status) is { } error)
            {
                extensions[CodeExtension] = error.Code;
            }
        });
    }
}
