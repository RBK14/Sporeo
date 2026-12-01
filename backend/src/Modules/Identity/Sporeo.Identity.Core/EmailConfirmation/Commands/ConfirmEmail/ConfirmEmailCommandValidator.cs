// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Core.EmailConfirmation.Commands.ConfirmEmail;

/// <summary>
/// Validates the shape of <see cref="ConfirmEmailCommand"/>. The token itself is checked by the account store.
/// </summary>
internal sealed class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty().WithError(Errors.Account.UserIdRequired);
        RuleFor(command => command.Token).NotEmpty().WithError(Errors.Account.TokenRequired);
    }
}
