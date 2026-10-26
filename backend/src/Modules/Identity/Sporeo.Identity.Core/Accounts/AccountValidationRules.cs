using FluentValidation;
using Sporeo.BuildingBlocks.Application.Validation;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Core.Accounts;

/// <summary>
/// Validation rules shared by the commands that take an e-mail address.
/// </summary>
internal static class AccountValidationRules
{
    /// <summary>
    /// Requires an e-mail address that fits an account and has the shape of one.
    /// </summary>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <param name="rule">The rule of the e-mail address.</param>
    /// <returns>The rule for chaining.</returns>
    public static IRuleBuilderOptions<T, string?> AccountEmail<T>(this IRuleBuilder<T, string?> rule) =>
        rule.NotEmpty().WithError(Errors.Account.EmailRequired)
            .MaximumLength(AccountRules.EmailMaxLength).WithError(Errors.Account.EmailTooLong)
            .EmailAddress().WithError(Errors.Account.InvalidEmail);
}
