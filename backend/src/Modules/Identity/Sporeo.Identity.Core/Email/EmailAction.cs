namespace Sporeo.Identity.Core.Email;

/// <summary>
/// The link an e-mail asks the recipient to follow, e.g. to set a new password.
/// </summary>
/// <param name="Label">The text of the button.</param>
/// <param name="Url">The absolute address of the frontend page, see <see cref="FrontendLinks"/>.</param>
public sealed record EmailAction(string Label, Uri Url);
