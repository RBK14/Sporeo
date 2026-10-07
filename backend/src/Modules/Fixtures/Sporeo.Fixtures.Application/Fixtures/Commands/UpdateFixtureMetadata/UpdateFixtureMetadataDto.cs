using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;

/// <summary>
/// Manually entered fixture data for <see cref="UpdateFixtureMetadataCommand"/>. Replaces the current values as a whole.
/// </summary>
/// <param name="Name">The display name of the fixture.</param>
/// <param name="StartDate">The scheduled start date and time.</param>
/// <param name="VenueId">The venue where the fixture takes place, or <see langword="null"/> to remove the venue.</param>
public sealed record UpdateFixtureMetadataDto(
    string Name,
    DateTimeOffset StartDate,
    VenueId? VenueId);
