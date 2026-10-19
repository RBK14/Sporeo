namespace Sporeo.Identity.Core.Sessions;

/// <summary>
/// Client identifiers of the applications allowed to sign in. They are registered as OAuth clients
/// and sent as <c>client_id</c> in token requests, so they must not be renamed.
/// </summary>
public static class SignInClients
{
    /// <summary>
    /// The web application, including the administration panel.
    /// </summary>
    public const string Web = "sporeo-web";

    /// <summary>
    /// The mobile application.
    /// </summary>
    public const string Mobile = "sporeo-mobile";

    /// <summary>
    /// All registered clients.
    /// </summary>
    public static IReadOnlyList<string> All { get; } = [Web, Mobile];
}
