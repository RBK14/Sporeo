namespace Sporeo.Fixtures.Contracts.Fixtures.Requests;

/// <summary>
/// Route parameters for soft-deleting a single fixture.
/// </summary>
/// <param name="FixtureId">The identifier of the fixture to delete.</param>
public sealed record DeleteFixtureRequest(Guid FixtureId);
