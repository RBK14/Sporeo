using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.CancelFixture;

internal sealed class CancelFixtureCommandValidator : AbstractValidator<CancelFixtureCommand>
{
    public CancelFixtureCommandValidator()
    {
        RuleFor(command => command.FixtureId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
