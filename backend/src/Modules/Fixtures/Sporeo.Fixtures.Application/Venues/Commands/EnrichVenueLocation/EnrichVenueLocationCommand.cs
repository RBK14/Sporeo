using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.EnrichVenueLocation;

/// <summary>
/// Enriches a venue with coordinates/address resolved through geocoding.
/// </summary>
/// <param name="VenueId">The venue identifier.</param>
/// <param name="IgnoreCachedMiss">
/// Whether to query the geocoding provider again even when an earlier lookup of the same address found nothing;
/// set for retries requested by an administrator.
/// </param>
/// <remarks>
/// Idempotent: venues that already have coordinates are skipped successfully.
/// Failures from geocoding or domain updates are propagated so the outbox can retry.
/// </remarks>
public sealed record EnrichVenueLocationCommand(VenueId VenueId, bool IgnoreCachedMiss = false) : ICommand;
