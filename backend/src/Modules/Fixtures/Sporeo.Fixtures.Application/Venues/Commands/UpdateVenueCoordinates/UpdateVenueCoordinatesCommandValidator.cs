using FluentValidation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;

internal sealed class UpdateVenueCoordinatesCommandValidator : AbstractValidator<UpdateVenueCoordinatesCommand>
{
    public UpdateVenueCoordinatesCommandValidator()
    {
        RuleFor(command => command.VenueId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);

        RuleFor(command => command.Location)
            .NotNull()
            .WithErrorCode(Errors.AdminCommands.PayloadRequired.Code)
            .WithMessage(Errors.AdminCommands.PayloadRequired.Message);

        When(command => command.Location is not null, () =>
        {
            RuleFor(command => command.Location.Latitude)
                .InclusiveBetween(-90, 90)
                .WithErrorCode(DomainErrors.Venue.Coordinates.InvalidLatitude.Code)
                .WithMessage(DomainErrors.Venue.Coordinates.InvalidLatitude.Message);

            RuleFor(command => command.Location.Longitude)
                .InclusiveBetween(-180, 180)
                .WithErrorCode(DomainErrors.Venue.Coordinates.InvalidLongitude.Code)
                .WithMessage(DomainErrors.Venue.Coordinates.InvalidLongitude.Message);

            // An address without a country cannot be stored, so street or city alone would be silently dropped.
            RuleFor(command => command.Location.Country)
                .NotEmpty()
                .WithErrorCode(DomainErrors.Venue.Address.EmptyCountry.Code)
                .WithMessage(DomainErrors.Venue.Address.EmptyCountry.Message)
                .When(command => !string.IsNullOrWhiteSpace(command.Location.Street)
                    || !string.IsNullOrWhiteSpace(command.Location.City));

            RuleFor(command => command.Location.Street).WithinLength(FieldLengths.Street);
            RuleFor(command => command.Location.City).WithinLength(FieldLengths.City);
            RuleFor(command => command.Location.Country).WithinLength(FieldLengths.Country);
        });
    }
}
