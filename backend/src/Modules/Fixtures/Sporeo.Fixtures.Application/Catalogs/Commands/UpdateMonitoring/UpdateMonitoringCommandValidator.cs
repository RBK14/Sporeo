// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.ExternalProviders;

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
                .WithError(Errors.Catalog.UnknownProvider);

            sport.RuleForEach(s => s.Leagues).ChildRules(league =>
            {
                league.RuleFor(l => l.ProviderId)
                    .NotEmpty()
                    .WithErrorCode(Errors.Catalog.InvalidRequest.Code)
                    .WithMessage("League provider id is required.");

                league.RuleFor(l => l.ProviderKey)
                    .Must(KnownExternalProviders.IsKnown)
                    .WithError(Errors.Catalog.UnknownProvider);
            });
        });
    }
}
