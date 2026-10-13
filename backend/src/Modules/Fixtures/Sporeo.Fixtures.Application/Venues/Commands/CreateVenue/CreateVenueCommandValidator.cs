using FluentValidation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;

internal sealed class CreateVenueCommandValidator : AbstractValidator<CreateVenueCommand>
{
    public CreateVenueCommandValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .WithErrorCode(DomainErrors.Venue.EmptyName.Code)
            .WithMessage(DomainErrors.Venue.EmptyName.Message);

        RuleFor(command => command.Latitude)
            .InclusiveBetween(-90, 90)
            .WithErrorCode(DomainErrors.Venue.Coordinates.InvalidLatitude.Code)
            .WithMessage(DomainErrors.Venue.Coordinates.InvalidLatitude.Message);

        RuleFor(command => command.Longitude)
            .InclusiveBetween(-180, 180)
            .WithErrorCode(DomainErrors.Venue.Coordinates.InvalidLongitude.Code)
            .WithMessage(DomainErrors.Venue.Coordinates.InvalidLongitude.Message);

        // A single coordinate cannot be stored, so it would be silently dropped.
        RuleFor(command => command.Latitude)
            .NotNull()
            .WithErrorCode(Errors.AdminCommands.FieldRequired.Code)
            .WithMessage(Errors.AdminCommands.FieldRequired.Message)
            .When(command => command.Longitude is not null);

        RuleFor(command => command.Longitude)
            .NotNull()
            .WithErrorCode(Errors.AdminCommands.FieldRequired.Code)
            .WithMessage(Errors.AdminCommands.FieldRequired.Message)
            .When(command => command.Latitude is not null);

        // An address without a country cannot be stored, so street or city alone would be silently dropped.
        RuleFor(command => command.Country)
            .NotEmpty()
            .WithErrorCode(DomainErrors.Venue.Address.EmptyCountry.Code)
            .WithMessage(DomainErrors.Venue.Address.EmptyCountry.Message)
            .When(command => !string.IsNullOrWhiteSpace(command.Street) || !string.IsNullOrWhiteSpace(command.City));

        RuleFor(command => command.Name).WithinLength(FieldLengths.VenueName);
        RuleFor(command => command.Street).WithinLength(FieldLengths.Street);
        RuleFor(command => command.City).WithinLength(FieldLengths.City);
        RuleFor(command => command.Country).WithinLength(FieldLengths.Country);
    }
}
