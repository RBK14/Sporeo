using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;

internal sealed class RetryVenueGeocodingCommandValidator : AbstractValidator<RetryVenueGeocodingCommand>
{
    public RetryVenueGeocodingCommandValidator()
    {
        RuleFor(command => command.VenueIds)
            .NotEmpty()
            .WithErrorCode(Errors.Venue.GeocodingRetryEmpty.Code)
            .WithMessage(Errors.Venue.GeocodingRetryEmpty.Message);

        // Each attempt is one rate-limited geocoding call, so a single request must not flood the outbox.
        RuleFor(command => command.VenueIds)
            .Must(venueIds => venueIds.Distinct().Count() <= Errors.Venue.MaxGeocodingRetryVenues)
            .WithErrorCode(Errors.Venue.GeocodingRetryTooMany.Code)
            .WithMessage(Errors.Venue.GeocodingRetryTooMany.Message)
            .When(command => command.VenueIds is not null);

        RuleForEach(command => command.VenueIds)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
