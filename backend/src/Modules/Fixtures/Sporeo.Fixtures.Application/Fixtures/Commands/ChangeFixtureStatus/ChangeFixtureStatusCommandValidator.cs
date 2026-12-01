// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Fixtures.Application.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.ChangeFixtureStatus;

internal sealed class ChangeFixtureStatusCommandValidator : AbstractValidator<ChangeFixtureStatusCommand>
{
    public ChangeFixtureStatusCommandValidator()
    {
        RuleFor(command => command.Status)
            .IsInEnum()
            .WithError(Errors.Fixture.InvalidStatus);
    }
}
