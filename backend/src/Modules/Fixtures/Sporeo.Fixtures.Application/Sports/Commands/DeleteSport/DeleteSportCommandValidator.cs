using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Sports.Commands.DeleteSport;

internal sealed class DeleteSportCommandValidator : AbstractValidator<DeleteSportCommand>
{
    public DeleteSportCommandValidator()
    {
        RuleFor(command => command.SportId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
