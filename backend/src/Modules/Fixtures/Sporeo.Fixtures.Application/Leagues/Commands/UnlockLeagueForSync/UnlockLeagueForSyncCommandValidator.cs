using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Leagues.Commands.UnlockLeagueForSync;

internal sealed class UnlockLeagueForSyncCommandValidator : AbstractValidator<UnlockLeagueForSyncCommand>
{
    public UnlockLeagueForSyncCommandValidator()
    {
        RuleFor(command => command.LeagueId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
