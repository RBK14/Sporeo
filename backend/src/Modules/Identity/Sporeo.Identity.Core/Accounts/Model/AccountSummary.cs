namespace Sporeo.Identity.Core.Accounts.Model;

/// <summary>
/// The basic data of an existing account.
/// </summary>
/// <param name="Id">The account identifier, used as the <c>sub</c> claim.</param>
/// <param name="Email">The e-mail address of the account.</param>
public sealed record AccountSummary(Guid Id, string Email);
