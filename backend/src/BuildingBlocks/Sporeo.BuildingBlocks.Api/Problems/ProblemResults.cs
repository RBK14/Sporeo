// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// Turns <see cref="Error"/> values into RFC 9457 problem responses with the shape shared by all module APIs:
/// a validation problem with the code and message of each field error (<see cref="ApiValidationProblem"/>), or a
/// problem with the error <c>code</c> (<see cref="ApiProblem"/>). The module decides the status code of each error.
/// </summary>
public static class ProblemResults
{
    /// <summary>
    /// The title of a validation problem.
    /// </summary>
    public const string ValidationTitle = "One or more validation errors occurred.";

    /// <summary>
    /// Creates a 400 validation problem whose field errors are keyed by camel-cased property path. Each field error
    /// carries its own code and message; the problem itself has the code of <see cref="ValidationError"/>.
    /// </summary>
    /// <param name="validationError">The validation error.</param>
    /// <returns>The validation problem result.</returns>
    public static IResult ToValidationProblem(ValidationError validationError)
    {
        var errors = validationError.Errors
            .GroupBy(e => string.IsNullOrWhiteSpace(e.PropertyName) ? e.Code : ToCamelCasePath(e.PropertyName!))
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => new FieldError(new ErrorCode(e.Code), e.Message)).ToArray());

        return Results.Problem(
            title: ValidationTitle,
            statusCode: StatusCodes.Status400BadRequest,
            extensions: new Dictionary<string, object?>
            {
                [CodedProblemDetailsExtensions.CodeExtension] = validationError.Code,
                ["errors"] = errors
            });
    }

    /// <summary>
    /// Creates a problem with the error message as detail and the error code in the <c>code</c> extension.
    /// </summary>
    /// <param name="error">The error.</param>
    /// <param name="statusCode">The status code chosen by the module for this error.</param>
    /// <returns>The problem result.</returns>
    public static IResult ToProblem(Error error, int statusCode) =>
        Results.Problem(
            detail: error.Message,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?>
            {
                [CodedProblemDetailsExtensions.CodeExtension] = error.Code
            });

    // Dictionary keys bypass the JSON naming policy, so property paths are camel-cased here
    // to match the response body (e.g. "Pagination.PageSize" -> "pagination.pageSize").
    private static string ToCamelCasePath(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
