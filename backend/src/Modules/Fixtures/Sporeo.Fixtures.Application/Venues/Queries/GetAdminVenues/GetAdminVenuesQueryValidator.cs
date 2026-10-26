using FluentValidation;
using Sporeo.Fixtures.Application.Common.Validation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;

/// <summary>
/// Validates <see cref="GetAdminVenuesQuery"/> paging and filter parameters.
/// </summary>
internal sealed class GetAdminVenuesQueryValidator : AbstractValidator<GetAdminVenuesQuery>
{
    public GetAdminVenuesQueryValidator()
    {
        RuleFor(query => query.Pagination)
            .NotNull()
            .WithErrorCode(Errors.Pagination.Required.Code)
            .WithMessage(Errors.Pagination.Required.Message);

        RuleFor(query => query.Filters)
            .NotNull()
            .WithErrorCode(Errors.AdminVenueFilters.Required.Code)
            .WithMessage(Errors.AdminVenueFilters.Required.Message);

        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        When(query => query.Filters is not null, () =>
        {
            RuleForEach(query => query.Filters.GeocodingStatuses)
                .IsInEnum()
                .OverridePropertyName("GeocodingStatuses")
                .WithErrorCode(Errors.AdminVenueFilters.InvalidGeocodingStatus.Code)
                .WithMessage(Errors.AdminVenueFilters.InvalidGeocodingStatus.Message);

            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.Country, "Country", Errors.AdminVenueFilters.CountryTooLongCode);
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.City, "City", Errors.AdminVenueFilters.CityTooLongCode);
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", Errors.AdminVenueFilters.SearchTermTooLongCode);
        });
    }
}
