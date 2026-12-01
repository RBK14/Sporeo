// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Core.Accounts.Commands.DeleteAccount;

/// <summary>
/// Validates the shape of <see cref="DeleteAccountCommand"/>. The password itself is checked by the account store.
/// </summary>
internal sealed class DeleteAccountCommandValidator : AbstractValidator<DeleteAccountCommand>
{
    public DeleteAccountCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty().WithError(Errors.Account.UserIdRequired);
        RuleFor(command => command.Password).NotEmpty().WithError(Errors.Account.PasswordRequired);
    }
}
