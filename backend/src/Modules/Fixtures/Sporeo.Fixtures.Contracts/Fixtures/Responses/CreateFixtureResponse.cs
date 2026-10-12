namespace Sporeo.Fixtures.Contracts.Fixtures.Responses;

/// <summary>
/// Response returned after successfully creating a fixture.
/// </summary>
/// <param name="Id">The identifier of the newly created fixture.</param>
public sealed record CreateFixtureResponse(Guid Id);
