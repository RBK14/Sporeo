using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Leagues.Commands.DisableLeagueMonitoring;

internal sealed class DisableLeagueMonitoringCommandValidator : AbstractValidator<DisableLeagueMonitoringCommand>
{
    public DisableLeagueMonitoringCommandValidator()
    {
        RuleFor(command => command.LeagueId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
