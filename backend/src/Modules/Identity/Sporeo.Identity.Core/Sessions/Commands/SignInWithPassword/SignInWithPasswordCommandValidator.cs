// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Core.Sessions.Commands.SignInWithPassword;

/// <summary>
/// Validates that <see cref="SignInWithPasswordCommand"/> carries the credentials.
/// The password rules are not checked here: an account may still have a password set under older rules.
/// </summary>
internal sealed class SignInWithPasswordCommandValidator : AbstractValidator<SignInWithPasswordCommand>
{
    public SignInWithPasswordCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().WithError(Errors.Account.EmailRequired);
        RuleFor(command => command.Password).NotEmpty().WithError(Errors.Account.PasswordRequired);
    }
}
