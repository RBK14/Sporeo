namespace Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;

/// <summary>
/// Thrown by a domain event handler when a dependency shared by other events, such as an external provider,
/// is temporarily unavailable, so the remaining events of the same type in the batch would fail the same way.
/// </summary>
/// <remarks>
/// The outbox retries the failing event as usual, then defers the remaining events of the same type in the batch
/// without spending their retry budget. Events of other types are processed as usual.
/// </remarks>
/// <param name="dependency">The name of the unavailable dependency, for example <c>thesportsdb</c>.</param>
/// <param name="message">The error message.</param>
/// <param name="retryAfter">How long to defer the remaining events; the outbox default applies when <see langword="null"/>.</param>
public sealed class DependencyUnavailableException(string dependency, string message, TimeSpan? retryAfter = null)
    : Exception(message)
{
    /// <summary>
    /// Gets the name of the unavailable dependency.
    /// </summary>
    public string Dependency { get; } = dependency;

    /// <summary>
    /// Gets how long to defer the remaining events, or <see langword="null"/> to use the outbox default.
    /// </summary>
    public TimeSpan? RetryAfter { get; } = retryAfter;
}
