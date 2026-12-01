// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.Identity.Core.Accounts;

namespace Sporeo.Identity.Core.Administrators.Commands.RevokeAdministrator;

/// <summary>
/// Validates the shape of <see cref="RevokeAdministratorCommand"/>.
/// </summary>
internal sealed class RevokeAdministratorCommandValidator : AbstractValidator<RevokeAdministratorCommand>
{
    public RevokeAdministratorCommandValidator()
    {
        // The handler looks up the trimmed address, so the rules check it the same way.
        RuleFor(command => command.Email == null ? null : command.Email.Trim())
            .AccountEmail()
            .OverridePropertyName(nameof(RevokeAdministratorCommand.Email));
    }
}
