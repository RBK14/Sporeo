// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Identity;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// Translates a failed <see cref="IdentityResult"/> into an <see cref="Error"/>, so Identity types never reach Core.
/// </summary>
internal static class IdentityErrorTranslator
{
    private const string PasswordErrorPrefix = "Password";

    /// <summary>
    /// The request field that carries the password on sign-up.
    /// </summary>
    private const string PasswordField = "Password";

    /// <summary>
    /// Translates the errors of a failed result.
    /// </summary>
    /// <param name="result">A failed result from <see cref="UserManager{TUser}"/>.</param>
    /// <param name="passwordField">
    /// The request field that broken password rules are reported under, e.g. <c>NewPassword</c> on a password reset.
    /// </param>
    /// <returns>
    /// <see cref="Errors.Account.EmailTaken"/> for a duplicate address, or a <see cref="ValidationError"/>
    /// with one field error per broken e-mail or password rule.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown for any other error, which means a bug or a misconfiguration rather than a mistake of the user.
    /// </exception>
    public static Error Translate(IdentityResult result, string passwordField = PasswordField)
    {
        if (result.Succeeded)
        {
            throw new InvalidOperationException("A successful result has no error to translate.");
        }

        if (result.Errors.Any(error => error.Code is
                nameof(IdentityErrorDescriber.DuplicateEmail) or
                nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return Errors.Account.EmailTaken;
        }

        var fieldErrors = new List<Error>();

        foreach (var error in result.Errors)
        {
            if (error.Code is nameof(IdentityErrorDescriber.InvalidEmail) or nameof(IdentityErrorDescriber.InvalidUserName))
            {
                if (!fieldErrors.Contains(Errors.Account.InvalidEmail))
                {
                    fieldErrors.Add(Errors.Account.InvalidEmail);
                }
            }
            // PasswordMismatch is a wrong current password, not a broken rule, so it stays unexpected here.
            else if (error.Code.StartsWith(PasswordErrorPrefix, StringComparison.Ordinal) &&
                     error.Code != nameof(IdentityErrorDescriber.PasswordMismatch))
            {
                fieldErrors.Add(new Error(Errors.Account.InvalidPasswordCode, error.Description)
                {
                    PropertyName = passwordField
                });
            }
            else
            {
                throw new InvalidOperationException(
                    $"Unexpected account store error '{error.Code}'.");
            }
        }

        return new ValidationError([.. fieldErrors]);
    }
}
