// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;

internal sealed class UpdateVenueCoordinatesCommandValidator : AbstractValidator<UpdateVenueCoordinatesCommand>
{
    public UpdateVenueCoordinatesCommandValidator()
    {
        RuleFor(command => command.Latitude)
            .InclusiveBetween(-90, 90)
            .WithError(DomainErrors.Venue.Coordinates.InvalidLatitude);

        RuleFor(command => command.Longitude)
            .InclusiveBetween(-180, 180)
            .WithError(DomainErrors.Venue.Coordinates.InvalidLongitude);

        // An address without a country cannot be stored, so street or city alone would be silently dropped.
        RuleFor(command => command.Country)
            .NotEmpty()
            .WithError(DomainErrors.Venue.Address.EmptyCountry)
            .When(command => !string.IsNullOrWhiteSpace(command.Street)
                || !string.IsNullOrWhiteSpace(command.City));

        RuleFor(command => command.Street).WithinLength(FieldLengths.Street);
        RuleFor(command => command.City).WithinLength(FieldLengths.City);
        RuleFor(command => command.Country).WithinLength(FieldLengths.Country);
    }
}
