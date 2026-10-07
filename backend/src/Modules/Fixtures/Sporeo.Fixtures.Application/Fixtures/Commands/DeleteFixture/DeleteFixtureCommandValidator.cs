using FluentValidation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.DeleteFixture;

internal sealed class DeleteFixtureCommandValidator : AbstractValidator<DeleteFixtureCommand>
{
    public DeleteFixtureCommandValidator()
    {
        RuleFor(command => command.FixtureId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);
    }
}
