using FluentValidation;
using Sporeo.Fixtures.Application.Common.Validation;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;

/// <summary>
/// Validates <see cref="GetAdminFixturesQuery"/> paging and filter parameters.
/// </summary>
internal sealed class GetAdminFixturesQueryValidator : AbstractValidator<GetAdminFixturesQuery>
{
    public GetAdminFixturesQueryValidator()
    {
        RuleFor(query => query.Pagination)
            .NotNull()
            .WithErrorCode("Pagination.Required")
            .WithMessage("Pagination is required.");

        RuleFor(query => query.Filters)
            .NotNull()
            .WithErrorCode("AdminFixtureFilters.Required")
            .WithMessage("Filters are required.");

        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        When(query => query.Filters is not null, () =>
        {
            PagedQueryValidationRules.ApplyDateRangeRule(
                this,
                query => query.Filters.DateFrom,
                query => query.Filters.DateTo,
                "AdminFixtureFilters.InvalidDateRange");

            RuleForEach(query => query.Filters.Statuses)
                .IsInEnum()
                .OverridePropertyName("Statuses")
                .WithErrorCode("AdminFixtureFilters.InvalidStatus")
                .WithMessage("Status filter contains an unknown fixture status.");

            RuleForEach(query => query.Filters.SyncStates)
                .IsInEnum()
                .OverridePropertyName("SyncStates")
                .WithErrorCode("AdminFixtureFilters.InvalidSyncState")
                .WithMessage("Synchronization state filter contains an unknown state.");

            RuleFor(query => query.Filters.ProviderKey)
                .NotEmpty()
                .OverridePropertyName("ProviderKey")
                .WithErrorCode("AdminFixtureFilters.ProviderKeyRequired")
                .WithMessage("ProviderKey is required when ProviderId is specified.")
                .When(query => query.Filters.ProviderId is not null);

            PagedQueryValidationRules.ApplyKnownProviderRule(this, query => query.Filters.ProviderKey, "ProviderKey");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.ProviderId, "ProviderId", "AdminFixtureFilters.ProviderIdTooLong");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", "AdminFixtureFilters.SearchTermTooLong");
        });
    }
}
