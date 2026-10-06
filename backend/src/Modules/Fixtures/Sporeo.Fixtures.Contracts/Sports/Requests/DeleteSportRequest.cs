namespace Sporeo.Fixtures.Contracts.Sports.Requests;

/// <summary>
/// Route parameters for soft-deleting the sport together with its leagues, seasons and fixtures.
/// </summary>
/// <param name="SportId">The identifier of the sport to delete.</param>
public sealed record DeleteSportRequest(Guid SportId);
