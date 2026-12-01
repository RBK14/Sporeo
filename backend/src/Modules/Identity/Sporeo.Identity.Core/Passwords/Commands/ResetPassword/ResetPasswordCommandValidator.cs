// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Core.Passwords.Commands.ResetPassword;

/// <summary>
/// Validates the shape of <see cref="ResetPasswordCommand"/>. The token and the password rules are checked by the
/// account store.
/// </summary>
internal sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty().WithError(Errors.Account.UserIdRequired);
        RuleFor(command => command.Token).NotEmpty().WithError(Errors.Account.TokenRequired);
        RuleFor(command => command.NewPassword).NotEmpty().WithError(Errors.Account.PasswordRequired);
    }
}
