// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common.Validation;
using Sporeo.Fixtures.Domain.Common;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;

/// <summary>
/// Validates <see cref="GetNearbyFixturesQuery"/> location and filter parameters.
/// </summary>
internal sealed class GetNearbyFixturesQueryValidator : AbstractValidator<GetNearbyFixturesQuery>
{
    public GetNearbyFixturesQueryValidator()
    {
        RuleFor(query => query.Latitude)
            .InclusiveBetween(-90, 90)
            .WithError(Errors.Venue.Coordinates.InvalidLatitude);

        RuleFor(query => query.Longitude)
            .InclusiveBetween(-180, 180)
            .WithError(Errors.Venue.Coordinates.InvalidLongitude);

        RuleFor(query => query.RadiusInMeters)
            .GreaterThan(0)
            .WithError(AppErrors.NearbyFixtures.InvalidRadius)
            .LessThanOrEqualTo(AppErrors.NearbyFixtures.MaxRadiusInMeters)
            .WithError(AppErrors.NearbyFixtures.RadiusTooLarge);

        RuleFor(query => query.Filters)
            .NotNull()
            .WithError(AppErrors.FixtureFilters.Required);

        When(query => query.Filters is not null, () =>
            PagedQueryValidationRules.ApplyDateRangeRule(
                this,
                query => query.Filters.DateFrom,
                query => query.Filters.DateTo,
                AppErrors.FixtureFilters.InvalidDateRange));
    }
}
