// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common.Validation;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Sports.Commands.CreateSport;

internal sealed class CreateSportCommandValidator : AbstractValidator<CreateSportCommand>
{
    public CreateSportCommandValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .WithError(Errors.Sport.EmptyName);

        RuleFor(command => command.Name).WithinLength(FieldLengths.SportName);
    }
}
