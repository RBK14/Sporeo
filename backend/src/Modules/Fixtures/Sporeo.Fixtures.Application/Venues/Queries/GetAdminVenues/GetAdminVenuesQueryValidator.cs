using FluentValidation;
using Sporeo.Fixtures.Application.Common.Validation;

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
            .WithErrorCode("Pagination.Required")
            .WithMessage("Pagination is required.");

        RuleFor(query => query.Filters)
            .NotNull()
            .WithErrorCode("AdminVenueFilters.Required")
            .WithMessage("Filters are required.");

        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        When(query => query.Filters is not null, () =>
        {
            RuleForEach(query => query.Filters.GeocodingStatuses)
                .IsInEnum()
                .OverridePropertyName("GeocodingStatuses")
                .WithErrorCode("AdminVenueFilters.InvalidGeocodingStatus")
                .WithMessage("Geocoding status filter contains an unknown status.");

            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.Country, "Country", "AdminVenueFilters.CountryTooLong");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.City, "City", "AdminVenueFilters.CityTooLong");
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", "AdminVenueFilters.SearchTermTooLong");
        });
    }
}
