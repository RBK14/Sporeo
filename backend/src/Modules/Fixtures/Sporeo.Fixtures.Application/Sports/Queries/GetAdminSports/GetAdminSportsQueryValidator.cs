using FluentValidation;
using Sporeo.Fixtures.Application.Common.Validation;
using Sporeo.Fixtures.Application.Common;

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
            .WithErrorCode(Errors.Pagination.Required.Code)
            .WithMessage(Errors.Pagination.Required.Message);

        RuleFor(query => query.Filters)
            .NotNull()
            .WithErrorCode(Errors.AdminSportFilters.Required.Code)
            .WithMessage(Errors.AdminSportFilters.Required.Message);

        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        When(query => query.Filters is not null, () =>
        {
            PagedQueryValidationRules.ApplyKnownProviderRule(this, query => query.Filters.ProviderKey, "ProviderKey");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", Errors.AdminSportFilters.SearchTermTooLongCode);
        });
    }
}
