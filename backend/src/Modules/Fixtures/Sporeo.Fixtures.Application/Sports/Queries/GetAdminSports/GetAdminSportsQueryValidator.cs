using FluentValidation;
using Sporeo.Fixtures.Application.Common.Validation;

namespace Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;

/// <summary>
/// Validates <see cref="GetAdminSportsQuery"/> paging and filter parameters.
/// </summary>
internal sealed class GetAdminSportsQueryValidator : AbstractValidator<GetAdminSportsQuery>
{
    public GetAdminSportsQueryValidator()
    {
        RuleFor(query => query.Pagination)
            .NotNull()
            .WithErrorCode("Pagination.Required")
            .WithMessage("Pagination is required.");

        RuleFor(query => query.Filters)
            .NotNull()
            .WithErrorCode("AdminSportFilters.Required")
            .WithMessage("Filters are required.");

        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        When(query => query.Filters is not null, () =>
        {
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.ExternalProviderName, "ExternalProviderName", "AdminSportFilters.ProviderNameTooLong");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", "AdminSportFilters.SearchTermTooLong");
        });
    }
}
