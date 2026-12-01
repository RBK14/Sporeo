// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Sporeo.BuildingBlocks.Api.Problems;

namespace Sporeo.BuildingBlocks.Api.OpenApi.Transformers;

/// <summary>
/// Describes <see cref="ErrorCode"/> as the string enum of the codes of the service, with the message of each code in
/// <c>x-enumDescriptions</c>, so a generated client gets the union of the codes instead of a string.
/// </summary>
internal sealed class ErrorCodeSchemaTransformer(ErrorCodeCatalog catalog) : IOpenApiSchemaTransformer
{
    // Read by Orval and other generators for the comments of the enum members.
    private const string EnumDescriptionsExtension = "x-enumDescriptions";

    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (context.JsonTypeInfo.Type != typeof(ErrorCode))
        {
            return Task.CompletedTask;
        }

        schema.Type = JsonSchemaType.String;
        schema.Properties = null;
        schema.Required = null;
        schema.Description = $"The stable error codes of the {catalog.ServiceName} API. Renaming a code breaks the contract.";
        schema.Enum = catalog.Entries.Select(entry => (JsonNode)JsonValue.Create(entry.Code)).ToList();
        schema.Extensions ??= new Dictionary<string, IOpenApiExtension>();
        schema.Extensions[EnumDescriptionsExtension] = new JsonNodeExtension(new JsonArray(catalog.Entries
            .Select(entry => (JsonNode?)JsonValue.Create(entry.Description ?? string.Empty))
            .ToArray()));

        return Task.CompletedTask;
    }
}
