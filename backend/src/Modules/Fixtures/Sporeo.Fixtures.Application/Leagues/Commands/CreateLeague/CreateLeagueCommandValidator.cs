// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Leagues.Commands.CreateLeague;

internal sealed class CreateLeagueCommandValidator : AbstractValidator<CreateLeagueCommand>
{
    public CreateLeagueCommandValidator()
    {
        RuleFor(command => command.SportId)
            .NotNull()
            .WithError(Errors.League.SportIdRequired);

        RuleFor(command => command.Name)
            .NotEmpty()
            .WithError(DomainErrors.League.EmptyName);

        RuleFor(command => command.Name).WithinLength(FieldLengths.LeagueName);
        RuleFor(command => command.Country).WithinLength(FieldLengths.Country);
    }
}
