// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Core.Accounts;

/// <summary>
/// Limits of the account data that the use cases validate before the account store sees it.
/// </summary>
public static class AccountRules
{
    /// <summary>
    /// The longest accepted e-mail address; the column of ASP.NET Core Identity holds 256 characters.
    /// </summary>
    public const int EmailMaxLength = 256;

    /// <summary>
    /// The shortest accepted display name, counted after trimming.
    /// </summary>
    public const int DisplayNameMinLength = 2;

    /// <summary>
    /// The longest accepted display name, counted after trimming.
    /// </summary>
    public const int DisplayNameMaxLength = 50;

    /// <summary>
    /// Requires an e-mail address that fits an account and has the shape of one.
    /// </summary>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <param name="rule">The rule of the e-mail address.</param>
    /// <returns>The rule for chaining.</returns>
    internal static IRuleBuilderOptions<T, string?> AccountEmail<T>(this IRuleBuilder<T, string?> rule) =>
        rule.NotEmpty().WithError(Errors.Account.EmailRequired)
            .MaximumLength(EmailMaxLength).WithError(Errors.Account.EmailTooLong)
            .EmailAddress().WithError(Errors.Account.InvalidEmail);

    /// <summary>
    /// Requires a display name whose trimmed length is within the limits; a blank name reports only that it is required.
    /// </summary>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <param name="rule">The rule of the display name.</param>
    /// <returns>The rule for chaining.</returns>
    internal static IRuleBuilderOptions<T, string> AccountDisplayName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithError(Errors.Account.DisplayNameRequired)
            .Must(name => string.IsNullOrWhiteSpace(name) || name.Trim().Length is >= DisplayNameMinLength and <= DisplayNameMaxLength)
            .WithError(Errors.Account.InvalidDisplayNameLength);
}
