// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Sporeo.BuildingBlocks.Api.Problems;

namespace Sporeo.BuildingBlocks.Api.OpenApi.Transformers;

/// <summary>
/// Makes sure the document has the problem schema, and with it the error codes of the service, even when no operation
/// references them: the 401 and 403 responses of <see cref="AuthorizationOperationTransformer"/> point to the problem,
/// and a document without operations still gives clients the types of the codes.
/// </summary>
internal sealed class ErrorCodeDocumentTransformer(ErrorCodeCatalog catalog) : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken) =>
        document.AddSchemaWithErrorCodesAsync(
            context,
            typeof(ApiProblem),
            catalog.ProblemSchemaName,
            catalog,
            cancellationToken);
}
