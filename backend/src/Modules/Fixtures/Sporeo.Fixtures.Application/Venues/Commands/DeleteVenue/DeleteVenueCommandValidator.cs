using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;

internal sealed class DeleteVenueCommandValidator : AbstractValidator<DeleteVenueCommand>
{
    public DeleteVenueCommandValidator()
    {
        RuleFor(command => command.VenueId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
