using FluentValidation;
using Sporeo.Fixtures.Application.Common.Validation;

namespace Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;

/// <summary>
/// Validates <see cref="GetAdminLeaguesQuery"/> paging and filter parameters.
/// </summary>
internal sealed class GetAdminLeaguesQueryValidator : AbstractValidator<GetAdminLeaguesQuery>
{
    public GetAdminLeaguesQueryValidator()
    {
        RuleFor(query => query.Pagination)
            .NotNull()
            .WithErrorCode("Pagination.Required")
            .WithMessage("Pagination is required.");

        RuleFor(query => query.Filters)
            .NotNull()
            .WithErrorCode("AdminLeagueFilters.Required")
            .WithMessage("Filters are required.");

        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        When(query => query.Filters is not null, () =>
        {
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.ExternalProviderName, "ExternalProviderName", "AdminLeagueFilters.ProviderNameTooLong");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", "AdminLeagueFilters.SearchTermTooLong");
        });
    }
}
