// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;

internal sealed class RetryVenueGeocodingCommandValidator : AbstractValidator<RetryVenueGeocodingCommand>
{
    public RetryVenueGeocodingCommandValidator()
    {
        RuleFor(command => command.VenueIds)
            .NotEmpty()
            .WithError(Errors.Venue.GeocodingRetryEmpty);

        // Each attempt is one rate-limited geocoding call, so a single request must not flood the queue.
        RuleFor(command => command.VenueIds)
            .Must(venueIds => venueIds.Distinct().Count() <= Errors.Venue.MaxGeocodingRetryVenues)
            .WithError(Errors.Venue.GeocodingRetryTooMany)
            .When(command => command.VenueIds is not null);

        RuleForEach(command => command.VenueIds)
            .NotNull()
            .WithError(Errors.AdminFilters.EmptyId);
    }
}
