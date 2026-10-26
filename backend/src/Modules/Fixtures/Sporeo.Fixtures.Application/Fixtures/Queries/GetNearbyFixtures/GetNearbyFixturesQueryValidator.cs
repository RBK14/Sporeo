using FluentValidation;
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
            .WithErrorCode(Errors.Venue.Coordinates.InvalidLatitude.Code)
            .WithMessage(Errors.Venue.Coordinates.InvalidLatitude.Message);

        RuleFor(query => query.Longitude)
            .InclusiveBetween(-180, 180)
            .WithErrorCode(Errors.Venue.Coordinates.InvalidLongitude.Code)
            .WithMessage(Errors.Venue.Coordinates.InvalidLongitude.Message);

        RuleFor(query => query.RadiusInMeters)
            .GreaterThan(0)
            .WithErrorCode(AppErrors.NearbyFixtures.InvalidRadius.Code)
            .WithMessage(AppErrors.NearbyFixtures.InvalidRadius.Message)
            .LessThanOrEqualTo(AppErrors.NearbyFixtures.MaxRadiusInMeters)
            .WithErrorCode(AppErrors.NearbyFixtures.RadiusTooLarge.Code)
            .WithMessage(AppErrors.NearbyFixtures.RadiusTooLarge.Message);

        RuleFor(query => query.Filters)
            .NotNull()
            .WithErrorCode(AppErrors.FixtureFilters.Required.Code)
            .WithMessage(AppErrors.FixtureFilters.Required.Message);

        PagedQueryValidationRules.ApplyFixtureFilterRules(this, query => query.Filters);
    }
}
