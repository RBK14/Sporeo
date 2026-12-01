// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Logging;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;

/// <summary>
/// Upserts venues from external fixture payloads into the local venue repository.
/// </summary>
internal sealed class VenueBatchUpsert(
    IVenueRepository venueRepository,
    ILogger logger)
{
    /// <summary>
    /// Upserts the venues of a plan and records the internal id of every venue a fixture may link to.
    /// </summary>
    /// <param name="providerKey">The provider of the chunk.</param>
    /// <param name="plan">The venues with their effective provider ids and the locked entities.</param>
    /// <param name="venueIdMap">Receives the internal venue id per effective provider id.</param>
    public void Process(
        ExternalProviderKey providerKey,
        VenueUpsertPlan plan,
        Dictionary<string, VenueId> venueIdMap)
    {
        foreach (var (providerId, incomingVenue) in plan.Venues)
        {
            var existingVenue = plan.ExistingVenues.GetValueOrDefault(providerId);

            if (existingVenue is null && plan.RelinkSources.TryGetValue(providerId, out var fallbackVenue))
            {
                var relinkOutcome = TryRelink(providerKey, providerId, incomingVenue, fallbackVenue);
                if (relinkOutcome == RelinkOutcome.Failed)
                    continue;

                if (relinkOutcome == RelinkOutcome.Relinked)
                    existingVenue = fallbackVenue;
            }

            if (existingVenue is not null)
            {
                venueIdMap[providerId] = existingVenue.Id;
                SyncExisting(providerKey, providerId, incomingVenue, existingVenue);
                continue;
            }

            if (plan.DeletedProviderIds.Contains(providerId))
            {
                // Deleted on purpose; do not re-create it and keep fixtures from being re-pointed to it.
                logger.LogDebug(
                    "Venue {ProviderKey}/{ProviderId} was skipped during sync: venue is deleted",
                    providerKey,
                    providerId);
                continue;
            }

            Create(providerKey, providerId, incomingVenue, venueIdMap);
        }
    }

    /// <summary>
    /// Moves a venue stored under its fallback key to the real id the provider now sends, instead of creating a duplicate.
    /// </summary>
    private RelinkOutcome TryRelink(
        ExternalProviderKey providerKey,
        string providerId,
        ExternalProviderFixtureVenueDto incomingVenue,
        Venue fallbackVenue)
    {
        if (!VenueMatching.CountriesCompatible(fallbackVenue.Address?.Country, incomingVenue.Country))
        {
            // Same name in another country is another venue; the real id gets its own.
            logger.LogDebug(
                "Venue {ProviderKey}/{ProviderId} not relinked to fallback venue {VenueId}: countries differ",
                providerKey,
                providerId,
                fallbackVenue.Id.Value);
            return RelinkOutcome.NotApplicable;
        }

        var previousProviderId = fallbackVenue.ExternalProviderId;
        if (previousProviderId is not null &&
            !VenueFallbackKey.IsFallback(previousProviderId) &&
            !string.Equals(previousProviderId, providerId, StringComparison.Ordinal))
        {
            // Another chunk relinked it to a different real id after the resolution; that is another venue.
            logger.LogWarning(
                "Venue {ProviderKey}/{ProviderId} not relinked: fallback venue {VenueId} was already relinked to {CurrentProviderId}",
                providerKey,
                providerId,
                fallbackVenue.Id.Value,
                previousProviderId);
            return RelinkOutcome.NotApplicable;
        }

        var providerRefResult = ExternalProviderRef.Create(providerKey, providerId);
        var relinkResult = providerRefResult.IsFailure
            ? Result.Failure(providerRefResult.Error)
            : fallbackVenue.RelinkToProvider(providerRefResult.Value);

        if (relinkResult.IsFailure)
        {
            // Skipped rather than created: a new venue would duplicate the fallback one. Its fixtures stay
            // without a venue mapping until the relink succeeds on a later sync.
            logger.LogWarning(
                "Venue {ProviderKey}/{ProviderId} skipped: relinking fallback venue {VenueId} failed with {ErrorCode}",
                providerKey,
                providerId,
                fallbackVenue.Id.Value,
                relinkResult.Error.Code);
            return RelinkOutcome.Failed;
        }

        logger.LogInformation(
            "Venue {VenueId} of {ProviderKey} relinked from {PreviousProviderId} to {ProviderId}",
            fallbackVenue.Id.Value,
            providerKey,
            previousProviderId,
            providerId);
        return RelinkOutcome.Relinked;
    }

    private void SyncExisting(
        ExternalProviderKey providerKey,
        string providerId,
        ExternalProviderFixtureVenueDto incomingVenue,
        Venue existingVenue)
    {
        if (!TryResolveCoordinates(incomingVenue, existingVenue.Coordinates, out var coordinates, out var coordError))
        {
            logger.LogWarning(
                "Skipping venue sync for {ProviderKey}/{ProviderId}: {ErrorCode}",
                providerKey,
                providerId,
                coordError);
            return;
        }

        if (!TryResolveAddress(incomingVenue, existingVenue.Address, out var address, out var addressError))
        {
            logger.LogWarning(
                "Skipping venue sync for {ProviderKey}/{ProviderId}: {ErrorCode}",
                providerKey,
                providerId,
                addressError);
            return;
        }

        var syncResult = existingVenue.SyncExternalData(incomingVenue.Name, address, coordinates);
        if (syncResult.IsFailure)
        {
            logger.LogInformation(
                "Venue {ProviderKey}/{ProviderId} was skipped during sync: {ErrorCode}",
                providerKey,
                providerId,
                syncResult.Error.Code);
        }
    }

    private void Create(
        ExternalProviderKey providerKey,
        string providerId,
        ExternalProviderFixtureVenueDto incomingVenue,
        Dictionary<string, VenueId> venueIdMap)
    {
        TryResolveCoordinates(incomingVenue, existing: null, out var newCoordinates, out _);
        TryResolveAddress(incomingVenue, existing: null, out var newAddress, out _);

        var providerRefResult = ExternalProviderRef.Create(providerKey, providerId);
        var newVenueResult = providerRefResult.IsFailure
            ? Result.Failure<Venue>(providerRefResult.Error)
            : Venue.CreateFromProvider(
                incomingVenue.Name,
                providerRefResult.Value,
                newAddress,
                newCoordinates);

        if (newVenueResult.IsFailure)
        {
            logger.LogWarning(
                "Failed to create venue {ProviderKey}/{ProviderId}: {ErrorCode}",
                providerKey,
                providerId,
                newVenueResult.Error.Code);
            return;
        }

        venueRepository.Add(newVenueResult.Value);
        venueIdMap[providerId] = newVenueResult.Value.Id;
    }

    private static bool TryResolveCoordinates(
        ExternalProviderFixtureVenueDto incomingVenue,
        Coordinates? existing,
        out Coordinates? coordinates,
        out string? errorCode)
    {
        errorCode = null;

        if (incomingVenue.Latitude.HasValue && incomingVenue.Longitude.HasValue)
        {
            var coordResult = Coordinates.Create(incomingVenue.Latitude.Value, incomingVenue.Longitude.Value);
            if (coordResult.IsFailure)
            {
                coordinates = null;
                errorCode = coordResult.Error.Code;
                return false;
            }

            coordinates = coordResult.Value;
            return true;
        }

        coordinates = existing;
        return true;
    }

    private static bool TryResolveAddress(
        ExternalProviderFixtureVenueDto incomingVenue,
        Address? existing,
        out Address? address,
        out string? errorCode)
    {
        errorCode = null;

        var street = FirstNonWhiteSpace(incomingVenue.Street, existing?.Street);
        var city = FirstNonWhiteSpace(incomingVenue.City, existing?.City);
        var country = FirstNonWhiteSpace(incomingVenue.Country, existing?.Country);

        if (country is null)
        {
            address = existing;
            return true;
        }

        var addressResult = Address.Create(street, city, country);
        if (addressResult.IsFailure)
        {
            address = null;
            errorCode = addressResult.Error.Code;
            return false;
        }

        address = addressResult.Value;
        return true;
    }

    private static string? FirstNonWhiteSpace(string? primary, string? fallback)
    {
        if (!string.IsNullOrWhiteSpace(primary))
            return primary.Trim();

        if (!string.IsNullOrWhiteSpace(fallback))
            return fallback;

        return null;
    }

    private enum RelinkOutcome
    {
        NotApplicable,
        Relinked,
        Failed,
    }
}
