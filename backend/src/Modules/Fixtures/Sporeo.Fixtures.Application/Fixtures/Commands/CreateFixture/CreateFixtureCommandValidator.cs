// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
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
            .WithError(Errors.Fixture.SportIdRequired);

        RuleFor(command => command.LeagueId)
            .NotNull()
            .WithError(Errors.Fixture.LeagueIdRequiredForSeason)
            .When(command => command.SeasonId is not null);

        RuleFor(command => command.Name)
            .NotEmpty()
            .WithError(DomainErrors.Fixture.EmptyName);

        RuleFor(command => command.Name).WithinLength(FieldLengths.FixtureName);

        RuleFor(command => command.StartDate)
            .NotEqual(default(DateTimeOffset))
            .WithError(Errors.Fixture.StartDateRequired);
    }
}
