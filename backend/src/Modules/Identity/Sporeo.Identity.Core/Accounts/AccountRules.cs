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
}
