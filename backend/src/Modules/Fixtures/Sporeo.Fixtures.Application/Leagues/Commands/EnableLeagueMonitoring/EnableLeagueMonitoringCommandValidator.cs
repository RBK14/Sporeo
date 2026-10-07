using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Leagues.Commands.EnableLeagueMonitoring;

internal sealed class EnableLeagueMonitoringCommandValidator : AbstractValidator<EnableLeagueMonitoringCommand>
{
    public EnableLeagueMonitoringCommandValidator()
    {
        RuleFor(command => command.LeagueId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
