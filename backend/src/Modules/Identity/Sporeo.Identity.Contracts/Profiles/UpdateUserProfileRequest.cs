namespace Sporeo.Identity.Contracts.Profiles;

/// <summary>
/// Changes the profile of the signed-in user.
/// </summary>
/// <param name="DisplayName">The name shown to other users, 2 to 50 characters after trimming.</param>
public sealed record UpdateUserProfileRequest(string DisplayName);
