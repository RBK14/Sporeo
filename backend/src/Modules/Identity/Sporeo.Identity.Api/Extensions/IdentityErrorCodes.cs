// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Api.Extensions;

/// <summary>
/// The error codes the Identity API returns, with the codes every API shares. The OpenAPI document publishes them as
/// <c>IdentityErrorCode</c>.
/// </summary>
public static class IdentityErrorCodes
{
    /// <summary>
    /// The catalog of the codes.
    /// </summary>
    public static readonly ErrorCodeCatalog Catalog = ErrorCodeCatalog.Create("Identity", typeof(Errors));
}
