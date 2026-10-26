using FluentValidation;
using Sporeo.Fixtures.Application.Common.Validation;
using Sporeo.Fixtures.Application.Common;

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
            .WithErrorCode(Errors.Pagination.Required.Code)
            .WithMessage(Errors.Pagination.Required.Message);

        RuleFor(query => query.Filters)
            .NotNull()
            .WithErrorCode(Errors.AdminLeagueFilters.Required.Code)
            .WithMessage(Errors.AdminLeagueFilters.Required.Message);

        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        When(query => query.Filters is not null, () =>
        {
            PagedQueryValidationRules.ApplyKnownProviderRule(this, query => query.Filters.ProviderKey, "ProviderKey");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", Errors.AdminLeagueFilters.SearchTermTooLongCode);
        });
    }
}
