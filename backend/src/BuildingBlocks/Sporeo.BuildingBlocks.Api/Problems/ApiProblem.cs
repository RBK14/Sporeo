// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// The RFC 9457 problem that every error response of a Sporeo API has, with the stable error <see cref="Code"/>.
/// The OpenAPI document publishes it per service, as <c>{Service}Problem</c>, with the codes of that service.
/// </summary>
/// <remarks>
/// Only describes the response: the APIs write it as <c>ProblemDetails</c> with the <c>code</c> extension.
/// </remarks>
public sealed class ApiProblem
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
    /// The HTTP status code.
    /// </summary>
    public int? Status { get; init; }

    /// <summary>
    /// An explanation of this occurrence of the problem, in English, for logs and developers.
    /// </summary>
    public string? Detail { get; init; }

    /// <summary>
    /// The path of the request.
    /// </summary>
    public string? Instance { get; init; }

    /// <summary>
    /// The stable error code, which clients translate and react to. Renaming a code breaks the contract.
    /// </summary>
    public required ErrorCode Code { get; init; }

    /// <summary>
    /// The identifier of the trace of the request.
    /// </summary>
    public string? TraceId { get; init; }
}
