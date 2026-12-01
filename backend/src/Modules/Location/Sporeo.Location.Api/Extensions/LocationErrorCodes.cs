// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Location.Core.Common;

namespace Sporeo.Location.Api.Extensions;

/// <summary>
/// The error codes the Location API returns, with the codes every API shares. The OpenAPI document publishes them as
/// <c>LocationErrorCode</c>.
/// </summary>
public static class LocationErrorCodes
{
    /// <summary>
    /// The catalog of the codes.
    /// </summary>
    public static readonly ErrorCodeCatalog Catalog = ErrorCodeCatalog.Create("Location", typeof(Errors.Search));
}
