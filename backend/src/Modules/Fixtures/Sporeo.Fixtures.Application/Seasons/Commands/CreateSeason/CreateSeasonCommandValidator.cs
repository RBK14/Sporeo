// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Seasons.Commands.CreateSeason;

internal sealed class CreateSeasonCommandValidator : AbstractValidator<CreateSeasonCommand>
{
    public CreateSeasonCommandValidator()
    {
        RuleFor(command => command.LeagueId)
            .NotNull()
            .WithError(Errors.Season.LeagueIdRequired);

        RuleFor(command => command.Name)
            .NotEmpty()
            .WithError(DomainErrors.Season.EmptyName);

        RuleFor(command => command.Name).WithinLength(FieldLengths.SeasonName);
    }
}
