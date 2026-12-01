// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.Identity.Core.Accounts;

namespace Sporeo.Identity.Core.EmailConfirmation.Commands.ResendEmailConfirmation;

/// <summary>
/// Validates the shape of <see cref="ResendEmailConfirmationCommand"/>. A malformed address can have no account,
/// so rejecting it tells nothing about which accounts exist.
/// </summary>
internal sealed class ResendEmailConfirmationCommandValidator : AbstractValidator<ResendEmailConfirmationCommand>
{
    public ResendEmailConfirmationCommandValidator()
    {
        // The handler looks up the trimmed address, so the rules check it the same way.
        RuleFor(command => command.Email == null ? null : command.Email.Trim())
            .AccountEmail()
            .OverridePropertyName(nameof(ResendEmailConfirmationCommand.Email));
    }
}
