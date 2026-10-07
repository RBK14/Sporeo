using FluentValidation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Sports.Commands.UpdateSport;

internal sealed class UpdateSportCommandValidator : AbstractValidator<UpdateSportCommand>
{
    public UpdateSportCommandValidator()
    {
        RuleFor(command => command.SportId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);

        RuleFor(command => command.Sport)
            .NotNull()
            .WithErrorCode(Errors.AdminCommands.PayloadRequired.Code)
            .WithMessage(Errors.AdminCommands.PayloadRequired.Message);

        RuleFor(command => command.Sport.Name)
            .NotEmpty()
            .WithErrorCode(DomainErrors.Sport.EmptyName.Code)
            .WithMessage(DomainErrors.Sport.EmptyName.Message)
            .When(command => command.Sport is not null);

        RuleFor(command => command.Sport.Name)
            .WithinLength(FieldLengths.SportName)
            .When(command => command.Sport is not null);
    }
}
