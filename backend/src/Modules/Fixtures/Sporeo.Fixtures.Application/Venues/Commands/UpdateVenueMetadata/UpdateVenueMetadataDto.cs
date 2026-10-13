namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;

/// <summary>
/// Manually entered venue data for <see cref="UpdateVenueMetadataCommand"/>. Replaces the current values as a whole.
/// </summary>
/// <param name="Name">The display name of the venue.</param>
public sealed record UpdateVenueMetadataDto(string Name);
