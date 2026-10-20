namespace Sporeo.Identity.Contracts.Accounts;

/// <summary>
/// The account created by sign-up. It carries no tokens: the client signs in through the OAuth token endpoint.
/// </summary>
/// <param name="UserId">The identifier of the new account.</param>
public sealed record RegisteredUserResponse(Guid UserId);
