namespace Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;

/// <summary>
/// Thrown by a domain event handler when a dependency shared by other events, such as an external provider,
/// is temporarily unavailable, so the next events of the same type would fail the same way.
/// </summary>
/// <remarks>
/// The endpoint of the event skips its immediate retries and hands it to delayed redelivery; a series of these
/// failures pauses the endpoint for a while, so the waiting events do not spend their redeliveries meanwhile.
/// </remarks>
/// <param name="dependency">The name of the unavailable dependency, for example <c>thesportsdb</c>.</param>
/// <param name="message">The error message.</param>
public sealed class DependencyUnavailableException(string dependency, string message) : Exception(message)
{
    /// <summary>
    /// Gets the name of the unavailable dependency.
    /// </summary>
    public string Dependency { get; } = dependency;
}
