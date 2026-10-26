using FluentValidation;
using Sporeo.Fixtures.Application.Common.ExternalProviders;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Catalogs.Commands.UpdateMonitoring;

internal sealed class UpdateMonitoringCommandValidator : AbstractValidator<UpdateMonitoringCommand>
{
    public UpdateMonitoringCommandValidator()
    {
        RuleFor(command => command.Sports)
            .NotEmpty()
            .WithErrorCode(Errors.Catalog.InvalidRequest.Code)
            .WithMessage("At least one sport must be provided.");

        RuleForEach(command => command.Sports).ChildRules(sport =>
        {
            sport.RuleFor(s => s.ProviderId)
                .NotEmpty()
                .WithErrorCode(Errors.Catalog.InvalidRequest.Code)
                .WithMessage("Sport provider id is required.");

            sport.RuleFor(s => s.ProviderKey)
                .Must(KnownExternalProviders.IsKnown)
                .WithErrorCode(Errors.Catalog.UnknownProvider.Code)
                .WithMessage(Errors.Catalog.UnknownProvider.Message);

            sport.RuleForEach(s => s.Leagues).ChildRules(league =>
            {
                league.RuleFor(l => l.ProviderId)
                    .NotEmpty()
                    .WithErrorCode(Errors.Catalog.InvalidRequest.Code)
                    .WithMessage("League provider id is required.");

                league.RuleFor(l => l.ProviderKey)
                    .Must(KnownExternalProviders.IsKnown)
                    .WithErrorCode(Errors.Catalog.UnknownProvider.Code)
                    .WithMessage(Errors.Catalog.UnknownProvider.Message);
            });
        });
    }
}
