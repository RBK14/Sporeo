using System.ComponentModel.DataAnnotations;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

/// <summary>
/// Configuration of the Entity Framework inbox and outbox shared by the services.
/// </summary>
/// <remarks>
/// The inbox recognizes a duplicate only while it keeps the state of the first delivery, so the window must outlast
/// every resend of the same message: the redeliveries of this service, checked by
/// <see cref="EventBusOutboxOptionsValidator"/>, and the retries of the sending service, which cannot be checked here.
/// </remarks>
public sealed class EventBusOutboxOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "EventBus:Outbox";

    /// <summary>
    /// How long the inbox keeps the state of a consumed message to recognize it as a duplicate.
    /// </summary>
    [Range(
        typeof(TimeSpan),
        "00:01:00",
        "30.00:00:00",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true)]
    public TimeSpan DuplicateDetectionWindow { get; set; } = TimeSpan.FromDays(1);
}
