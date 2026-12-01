// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;

namespace Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;

/// <summary>
/// Validates <see cref="GetAdminLeaguesQuery"/> paging and filter parameters.
/// </summary>
internal sealed class GetAdminLeaguesQueryValidator : AbstractValidator<GetAdminLeaguesQuery>
{
    public GetAdminLeaguesQueryValidator()
    {
        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        RuleFor(query => query.Filters)
            .NotNull()
            .WithError(Errors.AdminLeagueFilters.Required);

        When(query => query.Filters is not null, () =>
        {
            PagedQueryValidationRules.ApplyKnownProviderRule(this, query => query.Filters.ProviderKey, "ProviderKey");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", Errors.AdminLeagueFilters.SearchTermTooLongCode);
        });
    }
}
