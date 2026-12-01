// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Sporeo.BuildingBlocks.Api.Problems;

namespace Sporeo.BuildingBlocks.Api.OpenApi;

/// <summary>
/// Adds schemas that no operation references, e.g. the problem of a document without operations or the OAuth error of
/// Identity, with their error codes as a reference to the <c>{Service}ErrorCode</c> enum.
/// </summary>
public static class ErrorCodeSchemaExtensions
{
    /// <summary>
    /// Adds the schema of <paramref name="type"/> as the component <paramref name="schemaName"/>, unless the document
    /// has it already. A document transformer gets the schema with the codes copied in, so each
    /// <see cref="ErrorCode"/> property is turned back into a reference to the enum of the codes.
    /// </summary>
    /// <param name="document">The OpenAPI document.</param>
    /// <param name="context">The context of the document transformer.</param>
    /// <param name="type">The type to describe.</param>
    /// <param name="schemaName">The name of the component.</param>
    /// <param name="errorCodes">The error codes of the service.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the component is added.</returns>
    public static async Task AddSchemaWithErrorCodesAsync(
        this OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        Type type,
        string schemaName,
        ErrorCodeCatalog errorCodes,
        CancellationToken cancellationToken)
    {
        if (document.Components?.Schemas?.ContainsKey(schemaName) == true)
        {
            return;
        }

        var schema = await context.GetOrCreateSchemaAsync(type, cancellationToken: cancellationToken);

        foreach (var (name, property) in schema.Properties?.ToList() ?? [])
        {
            if (!IsErrorCodeSchema(property, errorCodes))
            {
                continue;
            }

            if (document.Components?.Schemas?.ContainsKey(errorCodes.ErrorCodeSchemaName) != true)
            {
                document.AddComponent(errorCodes.ErrorCodeSchemaName, property);
            }

            schema.Properties![name] = new OpenApiSchemaReference(errorCodes.ErrorCodeSchemaName, document);
        }

        document.AddComponent(schemaName, schema);
    }

    private static bool IsErrorCodeSchema(IOpenApiSchema schema, ErrorCodeCatalog errorCodes) =>
        schema is OpenApiSchema { Enum: { } values }
        && values.Select(value => value.GetValue<string>()).SequenceEqual(errorCodes.Codes, StringComparer.Ordinal);
}
