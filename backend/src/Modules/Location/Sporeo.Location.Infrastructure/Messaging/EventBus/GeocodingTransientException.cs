using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Location.Infrastructure.Messaging.EventBus;

/// <summary>
/// Thrown when geocoding fails for a reason that may go away, such as an unreachable or rate-limited provider,
/// so the message is retried instead of reporting a failed outcome.
/// </summary>
/// <param name="error">The error reported by the geocoding service.</param>
public sealed class GeocodingTransientException(Error error)
    : Exception($"Geocoding failed with a transient error: {error.Code}")
{
    /// <summary>
    /// Gets the error code reported by the geocoding service.
    /// </summary>
    public string ErrorCode { get; } = error.Code;
}
