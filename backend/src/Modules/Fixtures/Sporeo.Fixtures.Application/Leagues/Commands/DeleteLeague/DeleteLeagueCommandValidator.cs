using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;

internal sealed class DeleteLeagueCommandValidator : AbstractValidator<DeleteLeagueCommand>
{
    public DeleteLeagueCommandValidator()
    {
        RuleFor(command => command.LeagueId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
