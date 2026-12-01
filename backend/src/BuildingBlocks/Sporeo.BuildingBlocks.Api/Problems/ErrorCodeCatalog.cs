// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Reflection;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Api.Problems;

/// <summary>
/// One stable error code of a service, with its English description when the code has a fixed message.
/// </summary>
/// <param name="Code">The error code.</param>
/// <param name="Description">The message of the error, or <see langword="null"/> when it varies per occurrence.</param>
public sealed record ErrorCodeEntry(string Code, string? Description);

/// <summary>
/// The error codes a service returns, read from its <c>Errors</c> classes, with the codes every service shares:
/// <see cref="ApiErrors"/>, <see cref="Error.NullValue"/> and the code of <see cref="ValidationError"/>.
/// The OpenAPI document publishes them as the <see cref="ErrorCodeSchemaName"/> enum.
/// </summary>
/// <remarks>
/// A code is read from a <c>public static readonly</c> <see cref="Error"/> field or from a <c>public const string</c>
/// field whose name ends with <c>Code</c>, in the given classes and the classes nested in them. An error built by a
/// factory method, with a message that names the failing value, needs such a constant beside it.
/// </remarks>
public sealed class ErrorCodeCatalog
{
    private const string CodeConstantSuffix = "Code";

    private ErrorCodeCatalog(string serviceName, IReadOnlyList<ErrorCodeEntry> entries)
    {
        ServiceName = serviceName;
        Entries = entries;
    }

    /// <summary>
    /// The name of the service, which prefixes the names of its schemas, e.g. <c>Identity</c>.
    /// </summary>
    public string ServiceName { get; }

    /// <summary>
    /// The codes, distinct and sorted ordinally.
    /// </summary>
    public IReadOnlyList<ErrorCodeEntry> Entries { get; }

    /// <summary>
    /// The codes alone, distinct and sorted ordinally.
    /// </summary>
    public IEnumerable<string> Codes => Entries.Select(entry => entry.Code);

    /// <summary>
    /// The name of the enum schema of the codes, e.g. <c>IdentityErrorCode</c>.
    /// </summary>
    public string ErrorCodeSchemaName => $"{ServiceName}ErrorCode";

    /// <summary>
    /// The name of the schema of <see cref="ApiProblem"/>, e.g. <c>IdentityProblem</c>.
    /// </summary>
    public string ProblemSchemaName => $"{ServiceName}Problem";

    /// <summary>
    /// The name of the schema of <see cref="ApiValidationProblem"/>, e.g. <c>IdentityValidationProblem</c>.
    /// </summary>
    public string ValidationProblemSchemaName => $"{ServiceName}ValidationProblem";

    /// <summary>
    /// The name of the schema of <see cref="FieldError"/>, e.g. <c>IdentityFieldError</c>. Its code is typed with the
    /// codes of the service too, so each service has its own.
    /// </summary>
    public string FieldErrorSchemaName => $"{ServiceName}FieldError";

    /// <summary>
    /// Reads the codes of a service from its <c>Errors</c> classes.
    /// </summary>
    /// <param name="serviceName">The name of the service, in PascalCase.</param>
    /// <param name="errorClasses">The <c>Errors</c> classes of the service.</param>
    /// <returns>The catalog.</returns>
    public static ErrorCodeCatalog Create(string serviceName, params Type[] errorClasses)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        var shared = new ErrorCodeEntry(new ValidationError([]).Code, ProblemResults.ValidationTitle);
        var entries = errorClasses
            .Append(typeof(ApiErrors))
            .Append(typeof(Error))
            .SelectMany(ReadEntries)
            .Append(shared)
            .GroupBy(entry => entry.Code, StringComparer.Ordinal)
            .Select(group => group.FirstOrDefault(entry => entry.Description is not null) ?? group.First())
            .OrderBy(entry => entry.Code, StringComparer.Ordinal)
            .ToList();

        return new ErrorCodeCatalog(serviceName, entries);
    }

    private static IEnumerable<ErrorCodeEntry> ReadEntries(Type type)
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

        foreach (var field in type.GetFields(Flags))
        {
            if (field.IsInitOnly && field.FieldType == typeof(Error) && field.GetValue(null) is Error error
                && !string.IsNullOrEmpty(error.Code))
            {
                yield return new ErrorCodeEntry(error.Code, error.Message);
            }
            else if (field.IsLiteral && field.FieldType == typeof(string)
                && field.Name.EndsWith(CodeConstantSuffix, StringComparison.Ordinal)
                && field.GetRawConstantValue() is string code)
            {
                yield return new ErrorCodeEntry(code, null);
            }
        }

        foreach (var nested in type.GetNestedTypes(BindingFlags.Public))
        {
            foreach (var entry in ReadEntries(nested))
            {
                yield return entry;
            }
        }
    }
}
