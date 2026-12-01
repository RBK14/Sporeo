// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// The 400 problem of a request that breaks validation rules, with the errors of each field. The OpenAPI document
/// publishes it per service, as <c>{Service}ValidationProblem</c>.
/// </summary>
/// <remarks>
/// Only describes the response: <see cref="ProblemResults.ToValidationProblem"/> writes it as <c>ProblemDetails</c>
/// with the <c>code</c> and <c>errors</c> extensions.
/// </remarks>
public sealed class ApiValidationProblem
{
    /// <summary>
    /// A URI reference that identifies the problem type.
    /// </summary>
    public string? Type { get; init; }

    /// <summary>
    /// A short summary of the problem type, in English.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// The HTTP status code, always 400.
    /// </summary>
    public int? Status { get; init; }

    /// <summary>
    /// An explanation of this occurrence of the problem, in English.
    /// </summary>
    public string? Detail { get; init; }

    /// <summary>
    /// The path of the request.
    /// </summary>
    public string? Instance { get; init; }

    /// <summary>
    /// Always <c>Error.ValidationFailure</c>; the codes of the broken rules are in <see cref="Errors"/>.
    /// </summary>
    public required ErrorCode Code { get; init; }

    /// <summary>
    /// The errors keyed by the camel-cased path of the field, e.g. <c>displayName</c> or <c>pagination.pageSize</c>.
    /// An error that belongs to no field is keyed by its code.
    /// </summary>
    public required IDictionary<string, FieldError[]> Errors { get; init; }

    /// <summary>
    /// The identifier of the trace of the request.
    /// </summary>
    public string? TraceId { get; init; }
}
