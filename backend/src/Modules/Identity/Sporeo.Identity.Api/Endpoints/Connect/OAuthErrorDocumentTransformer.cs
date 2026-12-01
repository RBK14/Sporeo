// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Sporeo.BuildingBlocks.Api.OpenApi;
using Sporeo.Identity.Api.Extensions;

namespace Sporeo.Identity.Api.Endpoints.Connect;

/// <summary>
/// Adds the <see cref="OAuthErrorResponse"/> schema, so clients generated from the document get the type of the
/// errors of <c>/connect/token</c>, whose operations the document leaves out.
/// </summary>
internal sealed class OAuthErrorDocumentTransformer : IOpenApiDocumentTransformer
{
    public const string SchemaName = "IdentityOAuthError";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken) =>
        document.AddSchemaWithErrorCodesAsync(
            context,
            typeof(OAuthErrorResponse),
            SchemaName,
            IdentityErrorCodes.Catalog,
            cancellationToken);
}
