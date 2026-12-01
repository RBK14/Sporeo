// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.Identity.Core.Accounts;

namespace Sporeo.Identity.Core.Administrators.Commands.CreateAdministrator;

/// <summary>
/// Validates the shape of <see cref="CreateAdministratorCommand"/> with the same rules as sign-up.
/// </summary>
internal sealed class CreateAdministratorCommandValidator : AbstractValidator<CreateAdministratorCommand>
{
    public CreateAdministratorCommandValidator()
    {
        // The handler stores the trimmed address, so the rules check it the same way.
        RuleFor(command => command.Email == null ? null : command.Email.Trim())
            .AccountEmail()
            .OverridePropertyName(nameof(CreateAdministratorCommand.Email));

        // The handler stores the trimmed name, so the length rule counts it the same way.
        RuleFor(command => command.DisplayName).AccountDisplayName();
    }
}
