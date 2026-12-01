// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common.Validation;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using FieldLengths = Sporeo.Fixtures.Domain.Common.FieldLengths;

namespace Sporeo.Fixtures.Application.Sports.Commands.UpdateSport;

internal sealed class UpdateSportCommandValidator : AbstractValidator<UpdateSportCommand>
{
    public UpdateSportCommandValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .WithError(DomainErrors.Sport.EmptyName);

        RuleFor(command => command.Name).WithinLength(FieldLengths.SportName);
    }
}
