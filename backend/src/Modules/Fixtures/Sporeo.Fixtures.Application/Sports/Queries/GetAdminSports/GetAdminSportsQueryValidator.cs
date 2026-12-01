// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;

namespace Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;

/// <summary>
/// Validates <see cref="GetAdminSportsQuery"/> paging and filter parameters.
/// </summary>
internal sealed class GetAdminSportsQueryValidator : AbstractValidator<GetAdminSportsQuery>
{
    public GetAdminSportsQueryValidator()
    {
        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        RuleFor(query => query.Filters)
            .NotNull()
            .WithError(Errors.AdminSportFilters.Required);

        When(query => query.Filters is not null, () =>
        {
            PagedQueryValidationRules.ApplyKnownProviderRule(this, query => query.Filters.ProviderKey, "ProviderKey");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", Errors.AdminSportFilters.SearchTermTooLongCode);
        });
    }
}
