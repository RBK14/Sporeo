// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.Identity.Core.Accounts;

namespace Sporeo.Identity.Core.Passwords.Commands.RequestPasswordReset;

/// <summary>
/// Validates the shape of <see cref="RequestPasswordResetCommand"/>. A malformed address can have no account,
/// so rejecting it tells nothing about which accounts exist.
/// </summary>
internal sealed class RequestPasswordResetCommandValidator : AbstractValidator<RequestPasswordResetCommand>
{
    public RequestPasswordResetCommandValidator()
    {
        // The handler looks up the trimmed address, so the rules check it the same way.
        RuleFor(command => command.Email == null ? null : command.Email.Trim())
            .AccountEmail()
            .OverridePropertyName(nameof(RequestPasswordResetCommand.Email));
    }
}
