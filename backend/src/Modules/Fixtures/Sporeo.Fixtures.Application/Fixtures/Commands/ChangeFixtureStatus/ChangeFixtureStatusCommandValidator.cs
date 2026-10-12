using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.ChangeFixtureStatus;

internal sealed class ChangeFixtureStatusCommandValidator : AbstractValidator<ChangeFixtureStatusCommand>
{
    public ChangeFixtureStatusCommandValidator()
    {
        RuleFor(command => command.FixtureId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);

        RuleFor(command => command.Status)
            .IsInEnum()
            .WithErrorCode(Errors.Fixture.InvalidStatus.Code)
            .WithMessage(Errors.Fixture.InvalidStatus.Message);
    }
}
