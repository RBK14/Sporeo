using FluentValidation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;

internal sealed class UpdateVenueMetadataCommandValidator : AbstractValidator<UpdateVenueMetadataCommand>
{
    public UpdateVenueMetadataCommandValidator()
    {
        RuleFor(command => command.VenueId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);

        RuleFor(command => command.Metadata)
            .NotNull()
            .WithErrorCode(Errors.AdminCommands.PayloadRequired.Code)
            .WithMessage(Errors.AdminCommands.PayloadRequired.Message);

        When(command => command.Metadata is not null, () =>
        {
            RuleFor(command => command.Metadata.Name)
                .NotEmpty()
                .WithErrorCode(DomainErrors.Venue.EmptyName.Code)
                .WithMessage(DomainErrors.Venue.EmptyName.Message);

            RuleFor(command => command.Metadata.Name).WithinLength(FieldLengths.VenueName);
        });
    }
}
