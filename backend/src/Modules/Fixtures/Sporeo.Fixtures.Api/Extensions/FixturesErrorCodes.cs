// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Api.Problems;
using ApplicationErrors = Sporeo.Fixtures.Application.Common.Errors;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Api.Extensions;

/// <summary>
/// The error codes the Fixtures API returns: those of the domain and of the application layer, with the codes every
/// API shares. The OpenAPI document publishes them as <c>FixturesErrorCode</c>.
/// </summary>
public static class FixturesErrorCodes
{
    /// <summary>
    /// The catalog of the codes.
    /// </summary>
    public static readonly ErrorCodeCatalog Catalog =
        ErrorCodeCatalog.Create("Fixtures", typeof(DomainErrors), typeof(ApplicationErrors));
}
