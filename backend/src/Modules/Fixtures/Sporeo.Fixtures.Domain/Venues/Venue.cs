// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Models;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.Rules;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Domain.Venues;

/// <summary>
/// Represents a sporting venue with optional address, coordinates, and external provider linkage.
/// </summary>
public sealed class Venue : AggregateRoot<VenueId>, IAuditable, IDeletable
{
    /// <summary>
    /// Gets the display name of the venue.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the postal address of the venue, if specified.
    /// </summary>
    public Address? Address { get; private set; }

    /// <summary>
    /// Gets the geographic coordinates of the venue, if specified.
    /// </summary>
    public Coordinates? Coordinates { get; private set; }

    /// <summary>
    /// Gets the key of the external data provider, if the venue originated from synchronization.
    /// </summary>
    public ExternalProviderKey? ExternalProviderKey { get; private set; }

    /// <summary>
    /// Gets the identifier assigned by the external data provider, if the venue originated from synchronization.
    /// </summary>
    public string? ExternalProviderId { get; private set; }

    /// <summary>
    /// Gets the identity of the venue at the external data provider, or <see langword="null"/> when it was created locally.
    /// </summary>
    public ExternalProviderRef? ExternalProviderRef => ExternalProviderRef.FromValues(ExternalProviderKey, ExternalProviderId);

    /// <summary>
    /// Gets a value indicating whether the venue has been manually edited and is locked from external synchronization.
    /// </summary>
    public bool IsManuallyEdited { get; private set; }

    /// <summary>
    /// Gets the outcome of resolving geographic coordinates for the venue.
    /// </summary>
    public GeocodingStatus GeocodingStatus { get; private set; }

    /// <summary>
    /// Gets the error code reported by the last failed geocoding attempt, if any.
    /// </summary>
    public string? GeocodingErrorCode { get; private set; }

    /// <summary>
    /// Gets the date and time of the last geocoding attempt, if any.
    /// </summary>
    public DateTimeOffset? LastGeocodingAttemptOn { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedOn { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset? ModifiedOn { get; private set; }

    /// <inheritdoc />
    public bool IsDeleted { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset? DeletedOn { get; private set; }

    private Venue(
        VenueId id,
        string name,
        Address? address,
        Coordinates? coordinates,
        ExternalProviderRef? providerRef,
        bool isManuallyEdited) : base(id)
    {
        Name = name;
        Address = address;
        Coordinates = coordinates;
        GeocodingStatus = ResolveGeocodingStatus(coordinates);
        ExternalProviderKey = providerRef?.ProviderKey;
        ExternalProviderId = providerRef?.ProviderId;
        IsManuallyEdited = isManuallyEdited;
        IsDeleted = false;
    }

    /// <summary>
    /// Creates a venue from external provider data.
    /// </summary>
    /// <param name="name">The display name of the venue.</param>
    /// <param name="providerRef">The identity of the venue at the external data provider.</param>
    /// <param name="address">The postal address of the venue, if known.</param>
    /// <param name="coordinates">The geographic coordinates of the venue, if known.</param>
    /// <returns>A successful result containing the new venue, or a failure when validation fails.</returns>
    public static Result<Venue> CreateFromProvider(
        string name,
        ExternalProviderRef providerRef,
        Address? address = null,
        Coordinates? coordinates = null)
    {
        ArgumentNullException.ThrowIfNull(providerRef);

        return Create(name, address, coordinates, providerRef, isManuallyEdited: false);
    }

    /// <summary>
    /// Creates a venue entered manually without external provider linkage.
    /// </summary>
    /// <param name="name">The display name of the venue.</param>
    /// <param name="address">The postal address of the venue, if known.</param>
    /// <param name="coordinates">The geographic coordinates of the venue, if known.</param>
    /// <returns>A successful result containing the new venue, or a failure when validation fails.</returns>
    public static Result<Venue> CreateManually(
        string name,
        Address? address = null,
        Coordinates? coordinates = null) =>
        Create(name, address, coordinates, providerRef: null, isManuallyEdited: true);

    /// <summary>
    /// Updates the venue with data received from an external provider.
    /// </summary>
    /// <param name="name">The display name of the venue.</param>
    /// <param name="address">The postal address of the venue, if known.</param>
    /// <param name="coordinates">The geographic coordinates of the venue, if known.</param>
    /// <returns>A successful result when synchronization succeeds; otherwise, a failure when the venue is locked, deleted, or validation fails.</returns>
    public Result SyncExternalData(
        string name,
        Address? address = null,
        Coordinates? coordinates = null)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        var syncGuard = CheckRule(new ManuallyEditedVenueCannotBeSyncedRule(this));
        if (syncGuard.IsFailure)
            return syncGuard;

        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return nameValidation;

        UpdateCoreFields(name, address, coordinates);

        return Result.Success();
    }

    /// <summary>
    /// Corrects the name of the venue entered by an administrator and locks the venue from external synchronization.
    /// The location of the venue stays unchanged; it is set with <see cref="SetLocationManually"/>.
    /// </summary>
    /// <param name="name">The display name of the venue.</param>
    /// <returns>A successful result when the update succeeds; otherwise, a failure when the venue is deleted or the name is empty.</returns>
    public Result UpdateManually(string name)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return nameValidation;

        Name = name;
        IsManuallyEdited = true;

        return Result.Success();
    }

    /// <summary>
    /// Sets the location of the venue entered by an administrator (for example when geocoding found nothing)
    /// and locks the venue from external synchronization. The name of the venue stays unchanged.
    /// </summary>
    /// <param name="address">The postal address of the venue, or <see langword="null"/> to remove it.</param>
    /// <param name="coordinates">The geographic coordinates of the venue.</param>
    /// <returns>A successful result when the location is set; otherwise, a failure when the venue is deleted.</returns>
    public Result SetLocationManually(Address? address, Coordinates coordinates)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        UpdateCoreFields(Name, address, coordinates);
        IsManuallyEdited = true;

        return Result.Success();
    }

    /// <summary>
    /// Applies a location resolved by geocoding. Manually edited venues receive the coordinates
    /// but keep their manually entered address.
    /// </summary>
    /// <param name="geocodedAddress">The address returned by the geocoding service, if any.</param>
    /// <param name="coordinates">The geographic coordinates resolved by the geocoding service.</param>
    /// <returns>
    /// A successful result when the location is applied or the venue already has coordinates; otherwise, a failure when the venue is deleted.
    /// Coordinates stored in the meantime (manually or by synchronization) take precedence over the geocoded ones.
    /// </returns>
    public Result ApplyGeocodedLocation(Address? geocodedAddress, Coordinates coordinates)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        if (Coordinates is not null)
            return Result.Success();

        if (!IsManuallyEdited)
            Address = geocodedAddress ?? Address;

        ApplyCoordinates(coordinates);
        LastGeocodingAttemptOn = SystemTimeProvider.Now;

        return Result.Success();
    }

    /// <summary>
    /// Records a failed geocoding attempt so administrators can review venues without coordinates.
    /// </summary>
    /// <param name="status">The failure outcome; must be <see cref="GeocodingStatus.NotFound"/> or <see cref="GeocodingStatus.Failed"/>.</param>
    /// <param name="errorCode">The error code reported by the geocoding service.</param>
    /// <returns>
    /// A successful result when the failure is recorded or the venue already has coordinates; otherwise, a failure when the venue
    /// is deleted or the status is not a failure outcome. A venue with coordinates is never marked as failed.
    /// </returns>
    public Result MarkGeocodingFailed(GeocodingStatus status, string errorCode)
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        if (status is not (GeocodingStatus.NotFound or GeocodingStatus.Failed))
            return Result.Failure(Errors.Venue.InvalidGeocodingFailureStatus);

        if (Coordinates is not null)
            return Result.Success();

        GeocodingStatus = status;
        GeocodingErrorCode = errorCode;
        LastGeocodingAttemptOn = SystemTimeProvider.Now;

        return Result.Success();
    }

    /// <summary>
    /// Requests another geocoding attempt for a venue that has no coordinates yet.
    /// </summary>
    /// <returns>
    /// A successful result with <see langword="true"/> when the retry is requested, or <see langword="false"/> when the venue
    /// already has coordinates and needs no retry; otherwise, a failure when the venue is deleted.
    /// </returns>
    public Result<bool> RequestGeocodingRetry()
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return Result.Failure<bool>(guard.Error);

        if (Coordinates is not null)
            return false;

        GeocodingStatus = GeocodingStatus.Pending;
        GeocodingErrorCode = null;
        AddDomainEvent(new VenueGeocodingRequestedDomainEvent(Id, IgnoreCachedMiss: true));

        return true;
    }

    /// <summary>
    /// Unlocks the venue for external synchronization, allowing future updates from providers to be applied.
    /// </summary>
    /// <returns>A successful result when the venue is unlocked; otherwise, a failure when the venue is deleted or not linked to an external provider.</returns>
    public Result UnlockForSync()
    {
        var guard = EnsureModifiable();
        if (guard.IsFailure) return guard;

        // A manually created venue is never matched by synchronization, so unlocking it would only hide that.
        if (ExternalProviderRef is null)
            return Result.Failure(Errors.Venue.NotLinkedToProvider);

        IsManuallyEdited = false;
        return Result.Success();
    }

    /// <summary>
    /// Replaces the provider identity of the venue, for example when a venue stored under a synthetic fallback identifier
    /// is now reported by the provider with its real identifier. Only the provider identifier changes; the venue data
    /// and the manual-edit lock stay untouched, so this is allowed for manually edited venues.
    /// </summary>
    /// <param name="providerRef">The new identity of the venue at the same external data provider.</param>
    /// <returns>
    /// A successful result when the identity is replaced or already equal (idempotent); otherwise, a failure when the venue is deleted,
    /// not linked to an external provider, or the provider differs.
    /// </returns>
    public Result RelinkToProvider(ExternalProviderRef providerRef)
    {
        ArgumentNullException.ThrowIfNull(providerRef);

        var guard = EnsureModifiable();
        if (guard.IsFailure)
            return guard;

        if (ExternalProviderRef is null)
            return Result.Failure(Errors.Venue.NotLinkedToProvider);

        if (providerRef.ProviderKey != ExternalProviderKey)
            return Result.Failure(Errors.Venue.ProviderMismatch);

        ExternalProviderId = providerRef.ProviderId;

        return Result.Success();
    }

    /// <summary>
    /// Soft-deletes the venue.
    /// </summary>
    /// <remarks>Idempotent when the venue is already deleted.</remarks>
    public void Delete() =>
        IsDeleted = true;

    /// <summary>
    /// Validates the name, builds the venue and, when it has no coordinates yet, requests its first geocoding.
    /// </summary>
    private static Result<Venue> Create(
        string name,
        Address? address,
        Coordinates? coordinates,
        ExternalProviderRef? providerRef,
        bool isManuallyEdited)
    {
        var nameValidation = ValidateName(name);
        if (nameValidation.IsFailure)
            return Result.Failure<Venue>(nameValidation.Error);

        var venue = new Venue(
            VenueId.New(),
            name,
            address,
            coordinates,
            providerRef,
            isManuallyEdited);

        if (coordinates is null)
            venue.AddDomainEvent(new VenueGeocodingRequestedDomainEvent(venue.Id, IgnoreCachedMiss: false));

        return venue;
    }

    private Result EnsureModifiable() =>
        IsDeleted
            ? Result.Failure(Errors.Venue.Deleted)
            : Result.Success();

    private static Result ValidateName(string name) =>
        string.IsNullOrWhiteSpace(name)
            ? Result.Failure(Errors.Venue.EmptyName)
            : Result.Success();

    private void UpdateCoreFields(
        string name,
        Address? address,
        Coordinates? coordinates)
    {
        Name = name;
        Address = address;
        ApplyCoordinates(coordinates);
    }

    /// <summary>
    /// Updates coordinates and the geocoding status. When the venue stays without coordinates,
    /// the recorded geocoding outcome is preserved so routine synchronization does not erase it.
    /// </summary>
    private void ApplyCoordinates(Coordinates? coordinates)
    {
        if (coordinates is null && Coordinates is null)
            return;

        Coordinates = coordinates;
        GeocodingStatus = ResolveGeocodingStatus(coordinates);
        GeocodingErrorCode = null;
    }

    private static GeocodingStatus ResolveGeocodingStatus(Coordinates? coordinates) =>
        coordinates is null ? GeocodingStatus.Pending : GeocodingStatus.Resolved;

#pragma warning disable CS8618
    /// <summary>
    /// Initializes a new instance of the <see cref="Venue"/> class.
    /// Intended for use by object-relational mappers.
    /// </summary>
    private Venue() { }
#pragma warning restore CS8618
}
