namespace Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;

/// <summary>
/// Manually entered league data for <see cref="UpdateLeagueMetadataCommand"/>. Replaces the current values as a whole.
/// </summary>
/// <param name="Name">The display name of the league.</param>
/// <param name="Country">The country in which the league operates, or <see langword="null"/> to clear it.</param>
public sealed record UpdateLeagueMetadataDto(string Name, string? Country);
