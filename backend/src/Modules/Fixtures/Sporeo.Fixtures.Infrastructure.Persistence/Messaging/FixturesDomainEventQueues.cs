namespace Sporeo.Fixtures.Infrastructure.Persistence.Messaging;

/// <summary>
/// The queues of the Fixtures event bus and of its domain events.
/// </summary>
/// <remarks>
/// Domain events are not contracts: only the Fixtures worker consumes them, so their queues carry the Fixtures
/// prefix. The context sends each event to its queue when it is saved, and the worker reads it from the same name.
/// </remarks>
public static class FixturesDomainEventQueues
{
    /// <summary>
    /// The prefix of every Fixtures queue.
    /// </summary>
    public const string EndpointPrefix = "fixtures";

    /// <summary>
    /// The queue of <c>VenueCreatedDomainEvent</c>.
    /// </summary>
    public const string VenueCreated = $"{EndpointPrefix}-venue-created";

    /// <summary>
    /// The queue of <c>VenueGeocodingRequestedDomainEvent</c>.
    /// </summary>
    public const string VenueGeocodingRequested = $"{EndpointPrefix}-venue-geocoding-requested";

    /// <summary>
    /// The queue of <c>LeagueMonitoringEnabledDomainEvent</c>.
    /// </summary>
    public const string LeagueMonitoringEnabled = $"{EndpointPrefix}-league-monitoring-enabled";

    /// <summary>
    /// The queue of <c>CatalogRefreshRequestedMessage</c>, which the API sends to the worker.
    /// </summary>
    public const string CatalogRefreshRequested = $"{EndpointPrefix}-catalog-refresh-requested";
}
