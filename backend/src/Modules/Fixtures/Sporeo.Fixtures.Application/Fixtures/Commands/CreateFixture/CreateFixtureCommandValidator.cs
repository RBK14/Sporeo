using FluentValidation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.CreateFixture;

internal sealed class CreateFixtureCommandValidator : AbstractValidator<CreateFixtureCommand>
{
    public CreateFixtureCommandValidator()
    {
        RuleFor(command => command.SportId)
            .NotNull()
            .WithErrorCode(Errors.Fixture.SportIdRequired.Code)
            .WithMessage(Errors.Fixture.SportIdRequired.Message);

        RuleFor(command => command.LeagueId)
            .NotNull()
            .WithErrorCode(Errors.Fixture.LeagueIdRequiredForSeason.Code)
            .WithMessage(Errors.Fixture.LeagueIdRequiredForSeason.Message)
            .When(command => command.SeasonId is not null);

        RuleFor(command => command.Name)
            .NotEmpty()
            .WithErrorCode(DomainErrors.Fixture.EmptyName.Code)
            .WithMessage(DomainErrors.Fixture.EmptyName.Message);

        RuleFor(command => command.Name).WithinLength(FieldLengths.FixtureName);

        RuleFor(command => command.StartDate)
            .NotEqual(default(DateTimeOffset))
            .WithErrorCode(Errors.Fixture.StartDateRequired.Code)
            .WithMessage(Errors.Fixture.StartDateRequired.Message);
    }
}
