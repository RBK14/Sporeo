namespace Sporeo.Identity.Core.Email.Model;

/// <summary>
/// The account an e-mail is sent to.
/// </summary>
/// <param name="UserId">The account identifier. Logs name the recipient by it, never by the address.</param>
/// <param name="Address">The e-mail address of the account.</param>
public sealed record EmailRecipient(Guid UserId, string Address);
