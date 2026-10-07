using FluentValidation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;

internal sealed class UpdateFixtureMetadataCommandValidator : AbstractValidator<UpdateFixtureMetadataCommand>
{
    public UpdateFixtureMetadataCommandValidator()
    {
        RuleFor(command => command.FixtureId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);

        RuleFor(command => command.Metadata)
            .NotNull()
            .WithErrorCode(Errors.AdminCommands.PayloadRequired.Code)
            .WithMessage(Errors.AdminCommands.PayloadRequired.Message);

        RuleFor(command => command.Metadata.Name)
            .NotEmpty()
            .WithErrorCode(DomainErrors.Fixture.EmptyName.Code)
            .WithMessage(DomainErrors.Fixture.EmptyName.Message)
            .When(command => command.Metadata is not null);

        RuleFor(command => command.Metadata.Name)
            .WithinLength(FieldLengths.FixtureName)
            .When(command => command.Metadata is not null);
    }
}
