// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Identity.Core.Common;

/// <summary>
/// Defines stable error codes for the identity bounded context.
/// </summary>
public static class Errors
{
    /// <summary>
    /// Errors related to accounts.
    /// </summary>
    public static class Account
    {
        /// <summary>
        /// Returned when another account already uses the e-mail address.
        /// </summary>
        public static readonly Error EmailTaken = new("Account.EmailTaken", "An account with this e-mail address already exists.");

        /// <summary>
        /// Code of a single broken password rule. Each rule is reported as a field error of the <c>Password</c> field
        /// inside a <see cref="ValidationError"/>, with a message that names the rule.
        /// </summary>
        public const string InvalidPasswordCode = "Account.InvalidPassword";

        /// <summary>
        /// Returned as a field error of the <c>Email</c> field when the e-mail address is not accepted as a user name.
        /// </summary>
        public static readonly Error InvalidEmail = new("Account.InvalidEmail", "The e-mail address is invalid.")
        {
            PropertyName = "Email"
        };

        /// <summary>
        /// Returned when a password reset link is malformed, has expired, was used already or belongs to no account.
        /// The cases share the message, so it does not tell which accounts exist.
        /// </summary>
        public static readonly Error InvalidResetToken = new(
            "Account.InvalidResetToken",
            "The password reset link is invalid or has expired. Ask for a new one.");

        /// <summary>
        /// Returned when an e-mail confirmation link is malformed, has expired, was spent by a change of the security
        /// stamp or belongs to no account. The cases share the message, so it does not tell which accounts exist.
        /// </summary>
        public static readonly Error InvalidConfirmationToken = new(
            "Account.InvalidConfirmationToken",
            "The confirmation link is invalid or has expired. Ask for a new one.");

        /// <summary>
        /// Returned when no account uses the e-mail address. Only the administrator CLI returns it: an HTTP answer
        /// would tell which addresses have an account.
        /// </summary>
        public static readonly Error NotFound = new("Account.NotFound", "No account uses this e-mail address.");

        /// <summary>
        /// Returned when the current password that confirms a change of the signed-in account is wrong.
        /// The attempt counts towards the lockout, like a failed sign-in.
        /// </summary>
        public static readonly Error IncorrectPassword = new("Account.IncorrectPassword", "The password is incorrect.");

        /// <summary>
        /// Returned when a change would leave the platform without an account in the <c>Admin</c> role: revoking
        /// the role or deleting the account, see <see cref="Administrators.AdministratorRules"/>.
        /// </summary>
        public static readonly Error LastAdministrator = new(
            "Account.LastAdministrator",
            "The last administrator cannot lose the role or be deleted. Grant the role to another account first.");

        /// <summary>
        /// Returned as a field error when the e-mail address is missing.
        /// </summary>
        public static readonly Error EmailRequired = new("Account.EmailRequired", "The e-mail address is required.");

        /// <summary>
        /// Returned as a field error when the e-mail address is longer than an account allows.
        /// </summary>
        public static readonly Error EmailTooLong = new(
            "Account.EmailTooLong",
            $"The e-mail address must not exceed {Accounts.AccountRules.EmailMaxLength} characters.");

        /// <summary>
        /// Returned as a field error when the password is missing.
        /// </summary>
        public static readonly Error PasswordRequired = new("Account.PasswordRequired", "The password is required.");

        /// <summary>
        /// Returned as a field error when the display name of a new account is missing.
        /// </summary>
        public static readonly Error DisplayNameRequired = new(
            "Account.DisplayNameRequired",
            "The display name is required.");

        /// <summary>
        /// Returned as a field error when the trimmed display name of a new account is too short or too long.
        /// </summary>
        public static readonly Error InvalidDisplayNameLength = new(
            "Account.InvalidDisplayNameLength",
            $"The display name must be between {Accounts.AccountRules.DisplayNameMinLength} and " +
            $"{Accounts.AccountRules.DisplayNameMaxLength} characters long.");

        /// <summary>
        /// Returned as a field error when the account identifier of an e-mail link or a command is missing.
        /// </summary>
        public static readonly Error UserIdRequired = new("Account.UserIdRequired", "The user id is required.");

        /// <summary>
        /// Returned as a field error when the token of an e-mail link is missing.
        /// </summary>
        public static readonly Error TokenRequired = new("Account.TokenRequired", "The token is required.");
    }

    /// <summary>
    /// Errors related to signing in and renewing sessions.
    /// </summary>
    public static class SignIn
    {
        /// <summary>
        /// Returned when the account does not exist or the password is wrong. Both cases share the message,
        /// so it does not tell which e-mail addresses have an account.
        /// </summary>
        public static readonly Error InvalidCredentials = new(
            "SignIn.InvalidCredentials",
            "The e-mail address or password is incorrect.");

        /// <summary>
        /// Returned when too many failed attempts have locked the account out for a while.
        /// </summary>
        public static readonly Error LockedOut = new(
            "SignIn.LockedOut",
            "The account is temporarily locked after too many failed sign-in attempts. Try again later.");

        /// <summary>
        /// Returned while confirmed addresses are required, when the password is right but the e-mail address of the
        /// account is not confirmed yet. Only a caller who knows the password learns it, so it tells nothing about
        /// which addresses have an account.
        /// </summary>
        public static readonly Error EmailNotConfirmed = new(
            "SignIn.EmailNotConfirmed",
            "Confirm your e-mail address before signing in. Ask for a new confirmation link if it has expired.");

        /// <summary>
        /// Returned on refresh when the account no longer exists or has ended its sessions.
        /// </summary>
        public static readonly Error SessionExpired = new(
            "SignIn.SessionExpired",
            "The session has expired. Sign in again.");
    }

    /// <summary>
    /// Errors related to user profiles.
    /// </summary>
    public static class Profile
    {
        /// <summary>
        /// Returned when the account has no profile. The profile is created from the registration event moments
        /// after sign-up, so a client asking right away may briefly get this.
        /// </summary>
        public static readonly Error NotFound = new(
            "Profile.NotFound",
            "The profile does not exist yet. It is created shortly after sign-up.");

        /// <summary>
        /// Returned as a field error when the display name is missing.
        /// </summary>
        public static readonly Error DisplayNameRequired = new(
            "Profile.DisplayNameRequired",
            "The display name is required.");

        /// <summary>
        /// Returned as a field error when the trimmed display name is too short or too long.
        /// </summary>
        public static readonly Error InvalidDisplayNameLength = new(
            "Profile.InvalidDisplayNameLength",
            $"The display name must be between {Profiles.UserProfileDisplayName.MinLength} and " +
            $"{Profiles.UserProfileDisplayName.MaxLength} characters long.");
    }

    /// <summary>
    /// Errors related to request rate limits.
    /// </summary>
    public static class RateLimiting
    {
        /// <summary>
        /// Returned when a client sends more requests than its limit allows.
        /// </summary>
        public static readonly Error TooManyRequests = new(
            "RateLimiting.TooManyRequests",
            "Too many requests; try again later.");
    }
}
