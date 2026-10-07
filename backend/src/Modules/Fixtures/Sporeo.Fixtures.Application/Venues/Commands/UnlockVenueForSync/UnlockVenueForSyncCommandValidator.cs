using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Venues.Commands.UnlockVenueForSync;

internal sealed class UnlockVenueForSyncCommandValidator : AbstractValidator<UnlockVenueForSyncCommand>
{
    public UnlockVenueForSyncCommandValidator()
    {
        RuleFor(command => command.VenueId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
