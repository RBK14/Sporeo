using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Seasons.Commands.DeleteSeason;

internal sealed class DeleteSeasonCommandValidator : AbstractValidator<DeleteSeasonCommand>
{
    public DeleteSeasonCommandValidator()
    {
        RuleFor(command => command.SeasonId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
