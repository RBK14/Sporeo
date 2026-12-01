// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;

/// <summary>
/// Validates <see cref="GetAdminFixturesQuery"/> paging and filter parameters.
/// </summary>
internal sealed class GetAdminFixturesQueryValidator : AbstractValidator<GetAdminFixturesQuery>
{
    public GetAdminFixturesQueryValidator()
    {
        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        RuleFor(query => query.Filters)
            .NotNull()
            .WithError(Errors.AdminFixtureFilters.Required);

        When(query => query.Filters is not null, () =>
        {
            PagedQueryValidationRules.ApplyDateRangeRule(
                this,
                query => query.Filters.DateFrom,
                query => query.Filters.DateTo,
                Errors.AdminFixtureFilters.InvalidDateRange);

            RuleForEach(query => query.Filters.Statuses)
                .IsInEnum()
                .OverridePropertyName("Statuses")
                .WithError(Errors.AdminFixtureFilters.InvalidStatus);

            RuleForEach(query => query.Filters.SyncStates)
                .IsInEnum()
                .OverridePropertyName("SyncStates")
                .WithError(Errors.AdminFixtureFilters.InvalidSyncState);

            RuleFor(query => query.Filters.ProviderKey)
                .NotEmpty()
                .OverridePropertyName("ProviderKey")
                .WithError(Errors.AdminFixtureFilters.ProviderKeyRequired)
                .When(query => query.Filters.ProviderId is not null);

            PagedQueryValidationRules.ApplyKnownProviderRule(this, query => query.Filters.ProviderKey, "ProviderKey");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.ProviderId, "ProviderId", Errors.AdminFixtureFilters.ProviderIdTooLongCode);
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", Errors.AdminFixtureFilters.SearchTermTooLongCode);
        });
    }
}
