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
    }
}
