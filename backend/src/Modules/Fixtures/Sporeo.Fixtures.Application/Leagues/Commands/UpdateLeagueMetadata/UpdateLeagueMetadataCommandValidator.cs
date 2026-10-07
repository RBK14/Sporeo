using FluentValidation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;

internal sealed class UpdateLeagueMetadataCommandValidator : AbstractValidator<UpdateLeagueMetadataCommand>
{
    public UpdateLeagueMetadataCommandValidator()
    {
        RuleFor(command => command.LeagueId)
            .NotNull()
            .WithErrorCode(Errors.AdminFilters.EmptyId.Code)
            .WithMessage(Errors.AdminFilters.EmptyId.Message);

        RuleFor(command => command.Metadata)
            .NotNull()
            .WithErrorCode(Errors.AdminCommands.PayloadRequired.Code)
            .WithMessage(Errors.AdminCommands.PayloadRequired.Message);

        RuleFor(command => command.Metadata.Name)
            .NotEmpty()
            .WithErrorCode(DomainErrors.League.EmptyName.Code)
            .WithMessage(DomainErrors.League.EmptyName.Message)
            .When(command => command.Metadata is not null);

        When(command => command.Metadata is not null, () =>
        {
            RuleFor(command => command.Metadata.Name).WithinLength(FieldLengths.LeagueName);
            RuleFor(command => command.Metadata.Country).WithinLength(FieldLengths.Country);
        });
    }
}
