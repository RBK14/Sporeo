// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.Identity.Core.Accounts;

namespace Sporeo.Identity.Core.Administrators.Commands.GrantAdministrator;

/// <summary>
/// Validates the shape of <see cref="GrantAdministratorCommand"/>.
/// </summary>
internal sealed class GrantAdministratorCommandValidator : AbstractValidator<GrantAdministratorCommand>
{
    public GrantAdministratorCommandValidator()
    {
        // The handler looks up the trimmed address, so the rules check it the same way.
        RuleFor(command => command.Email == null ? null : command.Email.Trim())
            .AccountEmail()
            .OverridePropertyName(nameof(GrantAdministratorCommand.Email));
    }
}
