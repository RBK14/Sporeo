namespace Sporeo.Fixtures.Contracts.Fixtures.Requests;

/// <summary>
/// Body for changing the status of a fixture manually. The fixture is locked from external synchronization.
/// </summary>
/// <param name="Status">The requested status (Scheduled, Live, Postponed, Cancelled, Finished); required. Unknown is set only by synchronization and cannot be requested.</param>
public sealed record ChangeFixtureStatusRequest(string? Status);
