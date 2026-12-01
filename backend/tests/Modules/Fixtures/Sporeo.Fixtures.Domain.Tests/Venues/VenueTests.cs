// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using VenueAggregate = Sporeo.Fixtures.Domain.Venues.Venue;

namespace Sporeo.Fixtures.Domain.Tests.Venue;

public class VenueTests
{
    private static Address ValidAddress =>
        Address.Create("Main St 1", "Warsaw", "Poland").Value;

    private static Coordinates ValidCoordinates =>
        Coordinates.Create(52.2297, 21.0122).Value;

    [Fact]
    public void CreateManually_ShouldCreateVenue()
    {
        var result = VenueAggregate.CreateManually("Stadium Arena", ValidAddress, ValidCoordinates);

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Stadium Arena");
        result.Value.Address.Should().Be(ValidAddress);
        result.Value.Coordinates.Should().Be(ValidCoordinates);
        result.Value.IsManuallyEdited.Should().BeTrue();
        result.Value.ExternalProviderKey.Should().BeNull();
        result.Value.ExternalProviderId.Should().BeNull();
    }

    [Fact]
    public void CreateManually_WithEmptyName_ShouldFail()
    {
        var result = VenueAggregate.CreateManually("  ");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.Venue.EmptyName);
    }

    [Fact]
    public void CreateFromProvider_ShouldPersistProviderMetadata()
    {
        var result = VenueAggregate.CreateFromProvider(
            "Stadium Arena",
            TestProviders.Ref("external-123", "provider-a"),
            ValidAddress,
            ValidCoordinates);

        result.IsSuccess.Should().BeTrue();
        result.Value.IsManuallyEdited.Should().BeFalse();
        result.Value.ExternalProviderKey!.Value.Should().Be("provider-a");
        result.Value.ExternalProviderId.Should().Be("external-123");
    }

    [Fact]
    public void SyncExternalData_FromProviderVenue_ShouldUpdateCoreFields()
    {
        var venue = CreateProviderVenue();
        var updatedAddress = Address.Create("New St 2", "Krakow", "Poland").Value;
        var updatedCoordinates = Coordinates.Create(50.0647, 19.9450).Value;

        var result = venue.SyncExternalData("Updated Arena", updatedAddress, updatedCoordinates);

        result.IsSuccess.Should().BeTrue();
        venue.Name.Should().Be("Updated Arena");
        venue.Address.Should().Be(updatedAddress);
        venue.Coordinates.Should().Be(updatedCoordinates);
    }

    [Fact]
    public void SyncExternalData_WhenManuallyEdited_ShouldFail()
    {
        var venue = CreateManualVenue();

        var result = venue.SyncExternalData("Provider Update");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.Venue.LockedForSync);
    }

    [Fact]
    public void UpdateManually_ShouldRenameKeepLocationAndLockSync()
    {
        var venue = CreateProviderVenue();
        var address = venue.Address;
        var coordinates = venue.Coordinates;

        var result = venue.UpdateManually("Manual Arena");

        result.IsSuccess.Should().BeTrue();
        venue.Name.Should().Be("Manual Arena");
        venue.Address.Should().Be(address);
        venue.Coordinates.Should().Be(coordinates);
        venue.IsManuallyEdited.Should().BeTrue();
        venue.SyncExternalData("Provider Update").Error.Should().Be(Errors.Venue.LockedForSync);
    }

    [Fact]
    public void UpdateManually_WithEmptyName_ShouldFailAndKeepVenueUnlocked()
    {
        var venue = CreateProviderVenue();

        var result = venue.UpdateManually("  ");

        result.Error.Should().Be(Errors.Venue.EmptyName);
        venue.Name.Should().Be("Stadium Arena");
        venue.IsManuallyEdited.Should().BeFalse();
    }

    [Fact]
    public void UpdateManually_WithoutCoordinatesAfterFailure_ShouldPreserveFailureStatus()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;
        venue.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound");

        venue.UpdateManually("Stadium Arena Renamed").IsSuccess.Should().BeTrue();

        venue.GeocodingStatus.Should().Be(GeocodingStatus.NotFound);
        venue.GeocodingErrorCode.Should().Be("Geocoding.NotFound");
    }

    [Fact]
    public void Delete_ShouldBeIdempotent()
    {
        var venue = CreateManualVenue();

        venue.Delete();
        venue.Delete();

        venue.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void DeletedVenue_ShouldBlockBusinessMutations()
    {
        var venue = CreateManualVenue();
        venue.Delete();

        venue.IsDeleted.Should().BeTrue();
        venue.SyncExternalData("Updated").Error.Should().Be(Errors.Venue.Deleted);
        venue.UpdateManually("Updated").Error.Should().Be(Errors.Venue.Deleted);
    }

    [Fact]
    public void UnlockForSync_ShouldAllowExternalSyncAgain()
    {
        var venue = CreateProviderVenue();
        venue.UpdateManually("Corrected").IsSuccess.Should().BeTrue();

        var unlock = venue.UnlockForSync();

        unlock.IsSuccess.Should().BeTrue();
        venue.IsManuallyEdited.Should().BeFalse();
        venue.SyncExternalData("Provider Update").IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void UnlockForSync_ForManuallyCreatedVenue_ShouldFail()
    {
        var venue = CreateManualVenue();

        var result = venue.UnlockForSync();

        result.Error.Should().Be(Errors.Venue.NotLinkedToProvider);
        venue.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public void RelinkToProvider_ShouldReplaceIdAndKeepVenueData()
    {
        var venue = CreateProviderVenue();
        venue.UpdateManually("Manual Arena").IsSuccess.Should().BeTrue();
        var address = venue.Address;
        var coordinates = venue.Coordinates;

        var result = venue.RelinkToProvider(TestProviders.Ref("real-456", "provider-a"));

        result.IsSuccess.Should().BeTrue();
        venue.ExternalProviderId.Should().Be("real-456");
        venue.ExternalProviderKey!.Value.Should().Be("provider-a");
        venue.Name.Should().Be("Manual Arena");
        venue.Address.Should().Be(address);
        venue.Coordinates.Should().Be(coordinates);
        venue.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public void RelinkToProvider_WithSameId_ShouldSucceedWithoutChange()
    {
        var venue = CreateProviderVenue();

        var result = venue.RelinkToProvider(TestProviders.Ref("external-123", "provider-a"));

        result.IsSuccess.Should().BeTrue();
        venue.ExternalProviderId.Should().Be("external-123");
    }

    [Fact]
    public void RelinkToProvider_OnDeletedVenue_ShouldFail()
    {
        var venue = CreateProviderVenue();
        venue.Delete();

        var result = venue.RelinkToProvider(TestProviders.Ref("real-456", "provider-a"));

        result.Error.Should().Be(Errors.Venue.Deleted);
        venue.ExternalProviderId.Should().Be("external-123");
    }

    [Fact]
    public void RelinkToProvider_ForManuallyCreatedVenue_ShouldFail()
    {
        var venue = CreateManualVenue();

        var result = venue.RelinkToProvider(TestProviders.Ref("real-456", "provider-a"));

        result.Error.Should().Be(Errors.Venue.NotLinkedToProvider);
        venue.ExternalProviderId.Should().BeNull();
    }

    [Fact]
    public void RelinkToProvider_WithDifferentProvider_ShouldFail()
    {
        var venue = CreateProviderVenue();

        var result = venue.RelinkToProvider(TestProviders.Ref("real-456", "provider-b"));

        result.Error.Should().Be(Errors.Venue.ProviderMismatch);
        venue.ExternalProviderId.Should().Be("external-123");
        venue.ExternalProviderKey!.Value.Should().Be("provider-a");
    }

    [Fact]
    public void SetLocationManually_ShouldSetLocationKeepNameAndLockFromSync()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a")).Value;
        venue.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound").IsSuccess.Should().BeTrue();

        var result = venue.SetLocationManually(ValidAddress, ValidCoordinates);

        result.IsSuccess.Should().BeTrue();
        venue.Name.Should().Be("Stadium Arena");
        venue.Address.Should().Be(ValidAddress);
        venue.Coordinates.Should().Be(ValidCoordinates);
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        venue.GeocodingErrorCode.Should().BeNull();
        venue.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public void SetLocationManually_OnDeletedVenue_ShouldFail()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a")).Value;
        venue.Delete();

        venue.SetLocationManually(ValidAddress, ValidCoordinates).Error.Should().Be(Errors.Venue.Deleted);
        venue.Coordinates.Should().BeNull();
    }

    [Fact]
    public void ApplyGeocodedLocation_WhenCoordinatesAlreadySet_ShouldKeepThem()
    {
        var venue = CreateManualVenue();
        var geocodedCoordinates = Coordinates.Create(50.06, 19.94).Value;

        var result = venue.ApplyGeocodedLocation(null, geocodedCoordinates);

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().Be(ValidCoordinates);
        venue.LastGeocodingAttemptOn.Should().BeNull();
    }

    [Fact]
    public void MarkGeocodingFailed_WhenCoordinatesAlreadySet_ShouldKeepResolvedStatus()
    {
        var venue = CreateProviderVenue();

        var result = venue.MarkGeocodingFailed(GeocodingStatus.Failed, "Geocoding.HttpError");

        result.IsSuccess.Should().BeTrue();
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        venue.GeocodingErrorCode.Should().BeNull();
    }

    [Fact]
    public void Create_WithoutCoordinates_ShouldBePendingGeocoding()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;

        venue.GeocodingStatus.Should().Be(GeocodingStatus.Pending);
        venue.LastGeocodingAttemptOn.Should().BeNull();
    }

    [Fact]
    public void Create_WithoutCoordinates_ShouldRequestFirstGeocodingUsingCachedMisses()
    {
        var fromProvider = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;
        var manual = VenueAggregate.CreateManually("Stadium Arena", ValidAddress).Value;

        foreach (var venue in new[] { fromProvider, manual })
        {
            var domainEvent = venue.DomainEvents.Should().ContainSingle()
                .Which.Should().BeOfType<VenueGeocodingRequestedDomainEvent>().Subject;
            domainEvent.VenueId.Should().Be(venue.Id);
            domainEvent.IgnoreCachedMiss.Should().BeFalse();
        }
    }

    [Fact]
    public void Create_WithCoordinates_ShouldBeResolved()
    {
        var fromProvider = CreateProviderVenue();
        var manual = CreateManualVenue();

        fromProvider.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        manual.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        fromProvider.DomainEvents.Should().BeEmpty();
        manual.DomainEvents.Should().BeEmpty();
    }

    [Theory]
    [InlineData(GeocodingStatus.NotFound)]
    [InlineData(GeocodingStatus.Failed)]
    public void MarkGeocodingFailed_ShouldRecordFailure(GeocodingStatus status)
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;

        var result = venue.MarkGeocodingFailed(status, "Geocoding.Error");

        result.IsSuccess.Should().BeTrue();
        venue.GeocodingStatus.Should().Be(status);
        venue.GeocodingErrorCode.Should().Be("Geocoding.Error");
        venue.LastGeocodingAttemptOn.Should().NotBeNull();
    }

    [Theory]
    [InlineData(GeocodingStatus.Pending)]
    [InlineData(GeocodingStatus.Resolved)]
    public void MarkGeocodingFailed_WithNonFailureStatus_ShouldFail(GeocodingStatus status)
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;

        var result = venue.MarkGeocodingFailed(status, "Geocoding.Error");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.Venue.InvalidGeocodingFailureStatus);
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Pending);
    }

    [Fact]
    public void MarkGeocodingFailed_OnDeletedVenue_ShouldFail()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;
        venue.Delete();

        var result = venue.MarkGeocodingFailed(GeocodingStatus.Failed, "Geocoding.Error");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.Venue.Deleted);
    }

    [Fact]
    public void SetLocationManually_AfterFailure_ShouldResolveAndClearError()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;
        venue.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound");

        venue.SetLocationManually(ValidAddress, ValidCoordinates);

        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        venue.GeocodingErrorCode.Should().BeNull();
    }

    [Fact]
    public void SyncExternalData_WithoutCoordinatesAfterFailure_ShouldPreserveFailureStatus()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;
        venue.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound");
        var lastAttempt = venue.LastGeocodingAttemptOn;

        var result = venue.SyncExternalData("Stadium Arena Renamed", ValidAddress);

        result.IsSuccess.Should().BeTrue();
        venue.Name.Should().Be("Stadium Arena Renamed");
        venue.GeocodingStatus.Should().Be(GeocodingStatus.NotFound);
        venue.GeocodingErrorCode.Should().Be("Geocoding.NotFound");
        venue.LastGeocodingAttemptOn.Should().Be(lastAttempt);
    }

    [Fact]
    public void SyncExternalData_RemovingCoordinates_ShouldResetToPending()
    {
        var venue = CreateProviderVenue();

        venue.SyncExternalData("Stadium Arena", ValidAddress, coordinates: null);

        venue.Coordinates.Should().BeNull();
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Pending);
    }

    [Fact]
    public void ApplyGeocodedLocation_OnManuallyEditedVenue_ShouldSetCoordinatesAndKeepAddress()
    {
        var venue = VenueAggregate.CreateManually("Stadium Arena", ValidAddress).Value;
        var geocodedAddress = Address.Create("Other St 2", "Krakow", "Poland").Value;

        var result = venue.ApplyGeocodedLocation(geocodedAddress, ValidCoordinates);

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().Be(ValidCoordinates);
        venue.Address.Should().Be(ValidAddress);
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        venue.LastGeocodingAttemptOn.Should().NotBeNull();
    }

    [Fact]
    public void ApplyGeocodedLocation_OnProviderVenue_ShouldUseGeocodedAddress()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;
        venue.MarkGeocodingFailed(GeocodingStatus.Failed, "Geocoding.HttpError");
        var geocodedAddress = Address.Create("Other St 2", "Krakow", "Poland").Value;

        var result = venue.ApplyGeocodedLocation(geocodedAddress, ValidCoordinates);

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().Be(ValidCoordinates);
        venue.Address.Should().Be(geocodedAddress);
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        venue.GeocodingErrorCode.Should().BeNull();
    }

    [Fact]
    public void ApplyGeocodedLocation_OnDeletedVenue_ShouldFail()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;
        venue.Delete();

        var result = venue.ApplyGeocodedLocation(null, ValidCoordinates);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.Venue.Deleted);
        venue.Coordinates.Should().BeNull();
    }

    [Fact]
    public void RequestGeocodingRetry_WithoutCoordinates_ShouldResetStatusAndRaiseEvent()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a"), ValidAddress).Value;
        venue.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound").IsSuccess.Should().BeTrue();
        venue.ClearDomainEvents();

        var result = venue.RequestGeocodingRetry();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Pending);
        venue.GeocodingErrorCode.Should().BeNull();
        var domainEvent = venue.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<VenueGeocodingRequestedDomainEvent>().Subject;
        domainEvent.VenueId.Should().Be(venue.Id);
        domainEvent.IgnoreCachedMiss.Should().BeTrue();
    }

    [Fact]
    public void RequestGeocodingRetry_WithCoordinates_ShouldSucceedWithoutEvent()
    {
        var venue = CreateProviderVenue();
        venue.ClearDomainEvents();

        var result = venue.RequestGeocodingRetry();

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeFalse();
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        venue.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void RequestGeocodingRetry_OnDeletedVenue_ShouldFail()
    {
        var venue = VenueAggregate.CreateFromProvider("Stadium Arena", TestProviders.Ref("external-123", "provider-a")).Value;
        venue.Delete();
        venue.ClearDomainEvents();

        var result = venue.RequestGeocodingRetry();

        result.Error.Should().Be(Errors.Venue.Deleted);
        venue.DomainEvents.Should().BeEmpty();
    }

    private static VenueAggregate CreateManualVenue()
    {
        return VenueAggregate.CreateManually("Stadium Arena", ValidAddress, ValidCoordinates).Value;
    }

    private static VenueAggregate CreateProviderVenue()
    {
        return VenueAggregate.CreateFromProvider(
            "Stadium Arena",
            TestProviders.Ref("external-123", "provider-a"),
            ValidAddress,
            ValidCoordinates).Value;
    }
}
