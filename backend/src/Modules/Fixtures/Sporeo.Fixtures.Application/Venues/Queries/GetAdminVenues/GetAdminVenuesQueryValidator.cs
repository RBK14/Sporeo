// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;

namespace Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;

/// <summary>
/// Validates <see cref="GetAdminVenuesQuery"/> paging and filter parameters.
/// </summary>
internal sealed class GetAdminVenuesQueryValidator : AbstractValidator<GetAdminVenuesQuery>
{
    public GetAdminVenuesQueryValidator()
    {
        PagedQueryValidationRules.ApplyPaginationRules(this, query => query.Pagination);

        RuleFor(query => query.Filters)
            .NotNull()
            .WithError(Errors.AdminVenueFilters.Required);

        When(query => query.Filters is not null, () =>
        {
            RuleForEach(query => query.Filters.GeocodingStatuses)
                .IsInEnum()
                .OverridePropertyName("GeocodingStatuses")
                .WithError(Errors.AdminVenueFilters.InvalidGeocodingStatus);

            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.Country, "Country", Errors.AdminVenueFilters.CountryTooLongCode);
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.City, "City", Errors.AdminVenueFilters.CityTooLongCode);
            PagedQueryValidationRules.ApplyMaxLengthRule(
                this, query => query.Filters.SearchTerm, "SearchTerm", Errors.AdminVenueFilters.SearchTermTooLongCode);
        });
    }
}
