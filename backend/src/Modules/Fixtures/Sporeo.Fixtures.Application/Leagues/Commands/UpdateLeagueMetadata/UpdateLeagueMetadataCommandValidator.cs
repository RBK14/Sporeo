// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;

internal sealed class UpdateLeagueMetadataCommandValidator : AbstractValidator<UpdateLeagueMetadataCommand>
{
    public UpdateLeagueMetadataCommandValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .WithError(DomainErrors.League.EmptyName);

        RuleFor(command => command.Name).WithinLength(FieldLengths.LeagueName);
        RuleFor(command => command.Country).WithinLength(FieldLengths.Country);
    }
}
