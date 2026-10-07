namespace Sporeo.Fixtures.Contracts.Sports.Requests;

/// <summary>
/// Body for correcting the display name of a sport.
/// </summary>
/// <param name="Name">The display name of the sport.</param>
public sealed record UpdateSportRequest(string Name);
