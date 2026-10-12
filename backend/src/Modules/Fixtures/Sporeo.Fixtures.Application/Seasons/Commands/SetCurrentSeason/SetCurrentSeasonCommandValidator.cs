using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Seasons.Commands.SetCurrentSeason;

internal sealed class SetCurrentSeasonCommandValidator : AbstractValidator<SetCurrentSeasonCommand>
{
    public SetCurrentSeasonCommandValidator()
    {
        RuleFor(command => command.SeasonId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
