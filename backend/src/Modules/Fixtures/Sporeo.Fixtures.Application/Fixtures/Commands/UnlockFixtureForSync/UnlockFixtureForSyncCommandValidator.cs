using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.UnlockFixtureForSync;

internal sealed class UnlockFixtureForSyncCommandValidator : AbstractValidator<UnlockFixtureForSyncCommand>
{
    public UnlockFixtureForSyncCommandValidator()
    {
        RuleFor(command => command.FixtureId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
