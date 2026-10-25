namespace Sporeo.Identity.Core.EmailConfirmation.Model;

/// <summary>
/// An e-mail confirmation token issued for an account, ready to be sent in a link.
/// </summary>
/// <remarks>
/// The token is created only when the e-mail is sent and travels in that e-mail alone: it is never logged, saved
/// or put into a message of the broker or the outbox.
/// </remarks>
/// <param name="UserId">The account identifier.</param>
/// <param name="Email">The e-mail address of the account, which the link confirms.</param>
/// <param name="Token">The token, already encoded for a URL.</param>
/// <param name="ExpiresAfter">How long the token stays valid.</param>
public sealed record EmailConfirmationTicket(Guid UserId, string Email, string Token, TimeSpan ExpiresAfter);
