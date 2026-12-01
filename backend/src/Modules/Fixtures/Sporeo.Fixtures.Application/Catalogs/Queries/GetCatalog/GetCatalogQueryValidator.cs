// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;

namespace Sporeo.Fixtures.Application.Catalogs.Queries.GetCatalog;

/// <summary>
/// Validates <see cref="GetCatalogQuery"/> paging parameters.
/// </summary>
internal sealed class GetCatalogQueryValidator : AbstractValidator<GetCatalogQuery>
{
    public GetCatalogQueryValidator()
    {
        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);
    }
}
