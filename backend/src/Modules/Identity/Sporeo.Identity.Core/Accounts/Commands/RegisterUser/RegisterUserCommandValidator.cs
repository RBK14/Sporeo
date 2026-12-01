// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Core.Accounts.Commands.RegisterUser;

/// <summary>
/// Validates the shape of <see cref="RegisterUserCommand"/>. The password rules are checked by the account store,
/// which reports each broken rule as an error of the <c>Password</c> field.
/// </summary>
internal sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        // The handler stores the trimmed address, so the rules check it the same way.
        // The rule reads a computed value, so it names the field itself; errors stay under Email.
        RuleFor(command => command.Email == null ? null : command.Email.Trim())
            .AccountEmail()
            .OverridePropertyName(nameof(RegisterUserCommand.Email));

        RuleFor(command => command.Password).NotEmpty().WithError(Errors.Account.PasswordRequired);

        // The handler stores the trimmed name, so the length rule counts it the same way.
        RuleFor(command => command.DisplayName).AccountDisplayName();
    }
}
