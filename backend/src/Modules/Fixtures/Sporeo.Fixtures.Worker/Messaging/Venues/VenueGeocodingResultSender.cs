// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;

namespace Sporeo.Fixtures.Worker.Messaging.Venues;

/// <summary>
/// Stores a geocoding outcome received from the Location service on the venue.
/// </summary>
internal static class VenueGeocodingResultSender
{
    /// <summary>
    /// Sends <paramref name="command"/> and decides whether the message must be retried.
    /// </summary>
    /// <remarks>
    /// The command is idempotent, so a message delivered more than once is stored once.
    /// A busy venue is transient and throws so the message is retried; any other failure, such as a deleted venue,
    /// cannot be fixed by retrying and is only logged.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown when the venue is locked by another operation.</exception>
    public static async Task ApplyGeocodingResultAsync(
        this ISender sender,
        ApplyVenueGeocodingResultCommand command,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        if (result.IsSuccess)
            return;

        if (result.Error == Errors.Locking.ResourceBusy)
            throw new InvalidOperationException($"Applying the geocoding result deferred: {result.Error.Code}");

        logger.LogWarning(
            "Could not store the geocoding result for venue {VenueId}. Reason: {Error}",
            command.VenueId,
            result.Error);
    }
}
