namespace Sporeo.Fixtures.Application.Sports.Commands.UpdateSport;

/// <summary>
/// Manually entered sport data for <see cref="UpdateSportCommand"/>.
/// </summary>
/// <param name="Name">The display name of the sport.</param>
public sealed record UpdateSportDto(string Name);
