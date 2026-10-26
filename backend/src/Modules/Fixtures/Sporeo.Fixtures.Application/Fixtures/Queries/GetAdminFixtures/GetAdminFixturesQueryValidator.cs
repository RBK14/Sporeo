using FluentValidation;
using Sporeo.Fixtures.Application.Common.Validation;
using Sporeo.Fixtures.Application.Common;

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
            .WithErrorCode(Errors.Pagination.Required.Code)
            .WithMessage(Errors.Pagination.Required.Message);

        RuleFor(query => query.Filters)
            .NotNull()
            .WithErrorCode(Errors.AdminFixtureFilters.Required.Code)
            .WithMessage(Errors.AdminFixtureFilters.Required.Message);

        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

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
                .WithErrorCode(Errors.AdminFixtureFilters.InvalidStatus.Code)
                .WithMessage(Errors.AdminFixtureFilters.InvalidStatus.Message);

            RuleForEach(query => query.Filters.SyncStates)
                .IsInEnum()
                .OverridePropertyName("SyncStates")
                .WithErrorCode(Errors.AdminFixtureFilters.InvalidSyncState.Code)
                .WithMessage(Errors.AdminFixtureFilters.InvalidSyncState.Message);

            RuleFor(query => query.Filters.ProviderKey)
                .NotEmpty()
                .OverridePropertyName("ProviderKey")
                .WithErrorCode(Errors.AdminFixtureFilters.ProviderKeyRequired.Code)
                .WithMessage(Errors.AdminFixtureFilters.ProviderKeyRequired.Message)
                .When(query => query.Filters.ProviderId is not null);

            PagedQueryValidationRules.ApplyKnownProviderRule(this, query => query.Filters.ProviderKey, "ProviderKey");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.ProviderId, "ProviderId", Errors.AdminFixtureFilters.ProviderIdTooLongCode);
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", Errors.AdminFixtureFilters.SearchTermTooLongCode);
        });
    }
}
