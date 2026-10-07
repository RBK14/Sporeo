using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;

/// <summary>
/// Sets the coordinates and address of a venue entered by an administrator (for example when geocoding found nothing)
/// and locks the venue from external synchronization.
/// Runs in an explicit transaction because the venue is locked against concurrent synchronization and geocoding.
/// Idempotent: repeating the request with the same data leaves the venue unchanged.
/// </summary>
/// <param name="VenueId">The identifier of the venue to update.</param>
/// <param name="Location">The manually entered location.</param>
public sealed record UpdateVenueCoordinatesCommand(VenueId VenueId, UpdateVenueCoordinatesDto Location)
    : ICommand, ITransactionalCommand;
