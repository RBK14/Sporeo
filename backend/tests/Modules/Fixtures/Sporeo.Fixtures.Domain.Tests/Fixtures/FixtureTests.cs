using FluentAssertions;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Domain.Tests.Fixtures;

public class FixtureTests
{
    private static readonly DateTimeOffset StartDate = new(2026, 2, 1, 18, 0, 0, TimeSpan.Zero);

    private static SportId SportId => SportId.FromValue(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    private static LeagueId LeagueId => LeagueId.FromValue(Guid.Parse("22222222-2222-2222-2222-222222222222"));
    private static SeasonId? SeasonId => null;
    private static VenueId VenueId => VenueId.FromValue(Guid.Parse("33333333-3333-3333-3333-333333333333"));

    [Fact]
    public void CreateManually_ShouldCreateFixture()
    {
        var result = Fixture.CreateManually(SportId, LeagueId, SeasonId, "Home vs Away", StartDate);

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Home vs Away");
        result.Value.Status.Should().Be(FixtureStatus.Scheduled);
        result.Value.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public void CreateManually_WithEmptyName_ShouldFail()
    {
        var result = Fixture.CreateManually(SportId, LeagueId, SeasonId, "  ", StartDate);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.Fixture.EmptyName);
    }

    [Fact]
    public void CreateFromProvider_ShouldPersistProviderMetadata()
    {
        var result = Fixture.CreateFromProvider(
            SportId,
            LeagueId,
            SeasonId,
            "Home vs Away",
            StartDate,
            TestProviders.Ref("external-123", "provider-a"));

        result.IsSuccess.Should().BeTrue();
        result.Value.IsManuallyEdited.Should().BeFalse();
        result.Value.ExternalProviderKey!.Value.Should().Be("provider-a");
        result.Value.ExternalProviderId.Should().Be("external-123");
    }

    [Fact]
    public void SyncExternalData_ShouldUpdateSeasonId()
    {
        var fixture = CreateProviderFixture();
        var seasonId = SeasonId.FromValue(Guid.Parse("44444444-4444-4444-4444-444444444444"));

        var result = fixture.SyncExternalData(SportId, LeagueId, seasonId, "Home vs Away", StartDate);

        result.IsSuccess.Should().BeTrue();
        fixture.SeasonId.Should().Be(seasonId);
    }

    [Fact]
    public void SyncExternalData_WhenManuallyEdited_ShouldFail()
    {
        var fixture = CreateManualFixture();

        var result = fixture.SyncExternalData(SportId, LeagueId, SeasonId, "Provider Update", StartDate);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.Fixture.LockedForSync);
    }

    [Fact]
    public void SyncFromProvider_WhenStatusTransitionInvalid_ShouldNotMutateFields()
    {
        var fixture = CreateProviderFixture();
        fixture.ChangeStatus(FixtureStatus.Cancelled).IsSuccess.Should().BeTrue();
        var originalName = fixture.Name;
        var originalStart = fixture.StartDate;

        var result = fixture.SyncFromProvider(
            SportId,
            LeagueId,
            SeasonId,
            "Updated Name",
            StartDate.AddDays(5),
            FixtureStatus.Scheduled,
            VenueId);

        result.IsFailure.Should().BeTrue();
        fixture.Name.Should().Be(originalName);
        fixture.StartDate.Should().Be(originalStart);
        fixture.Status.Should().Be(FixtureStatus.Cancelled);
        fixture.VenueId.Should().BeNull();
    }

    [Fact]
    public void SyncFromProvider_ShouldUpdateCoreFieldsStatusAndVenueAtomically()
    {
        var fixture = CreateProviderFixture();
        var seasonId = SeasonId.FromValue(Guid.Parse("44444444-4444-4444-4444-444444444444"));

        var result = fixture.SyncFromProvider(
            SportId,
            LeagueId,
            seasonId,
            "Updated Fixture",
            StartDate.AddDays(1),
            FixtureStatus.Postponed,
            VenueId);

        result.IsSuccess.Should().BeTrue();
        fixture.Name.Should().Be("Updated Fixture");
        fixture.SeasonId.Should().Be(seasonId);
        fixture.Status.Should().Be(FixtureStatus.Postponed);
        fixture.VenueId.Should().Be(VenueId);
    }

    [Fact]
    public void CorrectManually_ShouldUpdateNameDateAndVenueAndLockFromSync()
    {
        var fixture = CreateProviderFixture();
        var updatedStartDate = StartDate.AddDays(1);

        var result = fixture.CorrectManually("Updated Name", updatedStartDate, VenueId);

        result.IsSuccess.Should().BeTrue();
        fixture.Name.Should().Be("Updated Name");
        fixture.StartDate.Should().Be(updatedStartDate);
        fixture.VenueId.Should().Be(VenueId);
        fixture.SportId.Should().Be(SportId);
        fixture.LeagueId.Should().Be(LeagueId);
        fixture.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public void CorrectManually_WithoutVenue_ShouldRemoveVenue()
    {
        var fixture = CreateProviderFixture();
        fixture.AssignVenue(VenueId).IsSuccess.Should().BeTrue();

        var result = fixture.CorrectManually("Home vs Away", StartDate, venueId: null);

        result.IsSuccess.Should().BeTrue();
        fixture.VenueId.Should().BeNull();
    }

    [Fact]
    public void CorrectManually_WithEmptyName_ShouldFailWithoutChanges()
    {
        var fixture = CreateProviderFixture();

        var result = fixture.CorrectManually(" ", StartDate.AddDays(1), VenueId);

        result.Error.Should().Be(Errors.Fixture.EmptyName);
        fixture.StartDate.Should().Be(StartDate);
        fixture.VenueId.Should().BeNull();
        fixture.IsManuallyEdited.Should().BeFalse();
    }

    [Theory]
    [InlineData(FixtureStatus.Postponed, 1)]
    [InlineData(FixtureStatus.Scheduled, 1)]
    [InlineData(FixtureStatus.Unknown, 1)]
    public void ReleaseDeletedVenue_ForFixtureNotYetPlayed_ShouldRemoveVenue(FixtureStatus status, int daysUntilStart)
    {
        var fixture = CreateProviderFixture();
        fixture.AssignVenue(VenueId).IsSuccess.Should().BeTrue();
        fixture.ChangeStatus(status).IsSuccess.Should().BeTrue();

        var result = fixture.ReleaseDeletedVenue(VenueId, StartDate.AddDays(-daysUntilStart));

        result.IsSuccess.Should().BeTrue();
        fixture.VenueId.Should().BeNull();
    }

    [Theory]
    [InlineData(FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Finished)]
    [InlineData(FixtureStatus.Cancelled)]
    [InlineData(FixtureStatus.Unknown)]
    public void ReleaseDeletedVenue_ForFixtureThatHasTakenPlace_ShouldKeepVenue(FixtureStatus status)
    {
        var fixture = CreateProviderFixture();
        fixture.AssignVenue(VenueId).IsSuccess.Should().BeTrue();
        fixture.ChangeStatus(status).IsSuccess.Should().BeTrue();

        var result = fixture.ReleaseDeletedVenue(VenueId, StartDate.AddHours(1));

        result.IsSuccess.Should().BeTrue();
        fixture.VenueId.Should().Be(VenueId);
    }

    [Fact]
    public void ReleaseDeletedVenue_ForAnotherVenue_ShouldKeepVenue()
    {
        var fixture = CreateProviderFixture();
        fixture.AssignVenue(VenueId).IsSuccess.Should().BeTrue();

        var result = fixture.ReleaseDeletedVenue(VenueId.New(), StartDate.AddDays(-1));

        result.IsSuccess.Should().BeTrue();
        fixture.VenueId.Should().Be(VenueId);
    }

    [Fact]
    public void AssignVenue_ShouldSetVenue()
    {
        var fixture = CreateManualFixture();

        var result = fixture.AssignVenue(VenueId);

        result.IsSuccess.Should().BeTrue();
        fixture.VenueId.Should().Be(VenueId);
    }

    [Fact]
    public void UnassignVenue_ShouldClearVenue()
    {
        var fixture = CreateManualFixture();
        fixture.AssignVenue(VenueId).IsSuccess.Should().BeTrue();

        var result = fixture.UnassignVenue();

        result.IsSuccess.Should().BeTrue();
        fixture.VenueId.Should().BeNull();
    }

    [Fact]
    public void UnassignVenue_WithoutVenue_ShouldBeNoOp()
    {
        var fixture = CreateManualFixture();

        var result = fixture.UnassignVenue();

        result.IsSuccess.Should().BeTrue();
        fixture.VenueId.Should().BeNull();
    }

    [Fact]
    public void UnassignVenue_OnDeletedFixture_ShouldFail()
    {
        var fixture = CreateManualFixture();
        fixture.AssignVenue(VenueId).IsSuccess.Should().BeTrue();
        fixture.Delete().IsSuccess.Should().BeTrue();

        var result = fixture.UnassignVenue();

        result.Error.Should().Be(Errors.Fixture.Deleted);
        fixture.VenueId.Should().Be(VenueId);
    }

    [Fact]
    public void UnassignVenue_OnFinishedFixture_ShouldFail()
    {
        var fixture = CreateManualFixture();
        fixture.AssignVenue(VenueId).IsSuccess.Should().BeTrue();
        fixture.ChangeStatus(FixtureStatus.Finished).IsSuccess.Should().BeTrue();

        var result = fixture.UnassignVenue();

        result.Error.Should().Be(Errors.Fixture.Finished);
        fixture.VenueId.Should().Be(VenueId);
    }

    [Theory]
    [InlineData(FixtureStatus.Scheduled, FixtureStatus.Postponed)]
    [InlineData(FixtureStatus.Scheduled, FixtureStatus.Cancelled)]
    [InlineData(FixtureStatus.Scheduled, FixtureStatus.Finished)]
    [InlineData(FixtureStatus.Postponed, FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Postponed, FixtureStatus.Finished)]
    [InlineData(FixtureStatus.Scheduled, FixtureStatus.Live)]
    [InlineData(FixtureStatus.Postponed, FixtureStatus.Live)]
    [InlineData(FixtureStatus.Live, FixtureStatus.Postponed)]
    [InlineData(FixtureStatus.Live, FixtureStatus.Cancelled)]
    [InlineData(FixtureStatus.Live, FixtureStatus.Finished)]
    [InlineData(FixtureStatus.Scheduled, FixtureStatus.Unknown)]
    [InlineData(FixtureStatus.Postponed, FixtureStatus.Unknown)]
    [InlineData(FixtureStatus.Live, FixtureStatus.Unknown)]
    [InlineData(FixtureStatus.Unknown, FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Unknown, FixtureStatus.Live)]
    [InlineData(FixtureStatus.Unknown, FixtureStatus.Postponed)]
    [InlineData(FixtureStatus.Unknown, FixtureStatus.Cancelled)]
    [InlineData(FixtureStatus.Unknown, FixtureStatus.Finished)]
    public void ChangeStatus_WithAllowedTransition_ShouldSucceed(FixtureStatus from, FixtureStatus to)
    {
        var fixture = CreateManualFixture();
        fixture.ChangeStatus(from).IsSuccess.Should().BeTrue();

        var result = fixture.ChangeStatus(to);

        result.IsSuccess.Should().BeTrue();
        fixture.Status.Should().Be(to);
    }

    [Theory]
    [InlineData(FixtureStatus.Cancelled, FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Finished, FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Finished, FixtureStatus.Postponed)]
    [InlineData(FixtureStatus.Live, FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Cancelled, FixtureStatus.Live)]
    [InlineData(FixtureStatus.Finished, FixtureStatus.Live)]
    [InlineData(FixtureStatus.Cancelled, FixtureStatus.Unknown)]
    [InlineData(FixtureStatus.Finished, FixtureStatus.Unknown)]
    public void ChangeStatus_WithDisallowedTransition_ShouldFail(FixtureStatus from, FixtureStatus to)
    {
        var fixture = CreateManualFixture();
        fixture.ChangeStatus(from).IsSuccess.Should().BeTrue();

        var result = fixture.ChangeStatus(to);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOneOf(
            Errors.Fixture.Finished,
            Errors.Fixture.InvalidStatusTransition);
    }

    [Fact]
    public void FinishedFixture_ShouldBlockBusinessMutations()
    {
        var fixture = CreateFinishedFixture();

        fixture.AssignVenue(VenueId).Error.Should().Be(Errors.Fixture.Finished);
        fixture.SyncExternalData(SportId, LeagueId, SeasonId, "Updated", StartDate).Error.Should().Be(Errors.Fixture.Finished);
        fixture.CorrectManually("Updated", StartDate, null).Error.Should().Be(Errors.Fixture.Finished);
        fixture.ChangeStatus(FixtureStatus.Scheduled).Error.Should().Be(Errors.Fixture.Finished);
    }

    [Fact]
    public void FinishedFixture_ShouldAllowAdministrativeDelete()
    {
        var fixture = CreateFinishedFixture();

        var result = fixture.Delete();

        result.IsSuccess.Should().BeTrue();
        fixture.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Delete_ShouldBeIdempotent()
    {
        var fixture = CreateManualFixture();

        fixture.Delete().IsSuccess.Should().BeTrue();
        var secondDelete = fixture.Delete();

        secondDelete.IsSuccess.Should().BeTrue();
        fixture.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void DeletedFixture_ShouldBlockBusinessMutations()
    {
        var fixture = CreateManualFixture();
        fixture.Delete().IsSuccess.Should().BeTrue();

        fixture.AssignVenue(VenueId).Error.Should().Be(Errors.Fixture.Deleted);
        fixture.SyncExternalData(SportId, LeagueId, SeasonId, "Updated", StartDate).Error.Should().Be(Errors.Fixture.Deleted);
        fixture.CorrectManually("Updated", StartDate, null).Error.Should().Be(Errors.Fixture.Deleted);
        fixture.ChangeStatus(FixtureStatus.Postponed).Error.Should().Be(Errors.Fixture.Deleted);
    }

    [Fact]
    public void UnlockForSync_ShouldAllowExternalSyncAgain()
    {
        var fixture = CreateProviderFixture();
        fixture.CorrectManually("Corrected", StartDate, null).IsSuccess.Should().BeTrue();

        var unlock = fixture.UnlockForSync();

        unlock.IsSuccess.Should().BeTrue();
        fixture.IsManuallyEdited.Should().BeFalse();
        fixture.SyncExternalData(SportId, LeagueId, SeasonId, "Provider Update", StartDate).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void UnlockForSync_ForManuallyCreatedFixture_ShouldFail()
    {
        var fixture = CreateManualFixture();

        var result = fixture.UnlockForSync();

        result.Error.Should().Be(Errors.Fixture.NotLinkedToProvider);
        fixture.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public void UnlockForSync_OnCancelledFixture_ShouldFail()
    {
        var fixture = CreateProviderFixture();
        fixture.ChangeStatusManually(FixtureStatus.Cancelled).IsSuccess.Should().BeTrue();

        var result = fixture.UnlockForSync();

        result.Error.Should().Be(Errors.Fixture.CancelledCannotBeUnlocked);
        fixture.IsManuallyEdited.Should().BeTrue();
    }

    [Theory]
    [InlineData(FixtureStatus.Scheduled, FixtureStatus.Postponed)]
    [InlineData(FixtureStatus.Scheduled, FixtureStatus.Cancelled)]
    [InlineData(FixtureStatus.Scheduled, FixtureStatus.Finished)]
    [InlineData(FixtureStatus.Postponed, FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Postponed, FixtureStatus.Cancelled)]
    [InlineData(FixtureStatus.Postponed, FixtureStatus.Finished)]
    [InlineData(FixtureStatus.Cancelled, FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Cancelled, FixtureStatus.Postponed)]
    [InlineData(FixtureStatus.Unknown, FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Unknown, FixtureStatus.Live)]
    [InlineData(FixtureStatus.Unknown, FixtureStatus.Postponed)]
    [InlineData(FixtureStatus.Unknown, FixtureStatus.Cancelled)]
    [InlineData(FixtureStatus.Unknown, FixtureStatus.Finished)]
    public void ChangeStatusManually_WithAllowedTransition_ShouldChangeStatusAndLockFromSync(
        FixtureStatus from,
        FixtureStatus to)
    {
        var fixture = CreateProviderFixture();
        fixture.ChangeStatus(from).IsSuccess.Should().BeTrue();

        var result = fixture.ChangeStatusManually(to);

        result.IsSuccess.Should().BeTrue();
        fixture.Status.Should().Be(to);
        fixture.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public void ChangeStatusManually_ShouldKeepProviderFromOverwritingStatus()
    {
        var fixture = CreateProviderFixture();
        fixture.ChangeStatusManually(FixtureStatus.Postponed).IsSuccess.Should().BeTrue();

        var sync = fixture.SyncFromProvider(SportId, LeagueId, SeasonId, "Home vs Away", StartDate, FixtureStatus.Scheduled, null);

        sync.Error.Should().Be(Errors.Fixture.LockedForSync);
        fixture.Status.Should().Be(FixtureStatus.Postponed);
    }

    [Fact]
    public void ChangeStatusManually_FromCancelledToFinished_ShouldFail()
    {
        var fixture = CreateProviderFixture();
        fixture.ChangeStatus(FixtureStatus.Cancelled).IsSuccess.Should().BeTrue();

        var result = fixture.ChangeStatusManually(FixtureStatus.Finished);

        result.Error.Should().Be(Errors.Fixture.InvalidStatusTransition);
        fixture.Status.Should().Be(FixtureStatus.Cancelled);
        fixture.IsManuallyEdited.Should().BeFalse();
    }

    [Theory]
    [InlineData(FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Cancelled)]
    [InlineData(FixtureStatus.Finished)]
    public void ChangeStatusManually_OnFinishedFixture_ShouldFail(FixtureStatus to)
    {
        var fixture = CreateFinishedFixture();

        var result = fixture.ChangeStatusManually(to);

        result.Error.Should().Be(Errors.Fixture.Finished);
        fixture.Status.Should().Be(FixtureStatus.Finished);
    }

    [Theory]
    [InlineData(FixtureStatus.Scheduled)]
    [InlineData(FixtureStatus.Live)]
    [InlineData(FixtureStatus.Postponed)]
    [InlineData(FixtureStatus.Cancelled)]
    public void ChangeStatusManually_ToUnknown_ShouldFail(FixtureStatus from)
    {
        var fixture = CreateProviderFixture();
        fixture.ChangeStatus(from).IsSuccess.Should().BeTrue();

        var result = fixture.ChangeStatusManually(FixtureStatus.Unknown);

        result.Error.Should().Be(Errors.Fixture.InvalidStatusTransition);
        fixture.Status.Should().Be(from);
        fixture.IsManuallyEdited.Should().BeFalse();
    }

    [Fact]
    public void ChangeStatusManually_WithUndefinedStatus_ShouldFail()
    {
        var fixture = CreateProviderFixture();

        var result = fixture.ChangeStatusManually((FixtureStatus)42);

        result.Error.Should().Be(Errors.Fixture.InvalidStatusTransition);
        fixture.Status.Should().Be(FixtureStatus.Scheduled);
        fixture.IsManuallyEdited.Should().BeFalse();
    }

    [Fact]
    public void ChangeStatusManually_ShouldBeIdempotent()
    {
        var fixture = CreateProviderFixture();

        var first = fixture.ChangeStatusManually(FixtureStatus.Cancelled);
        var second = fixture.ChangeStatusManually(FixtureStatus.Cancelled);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        fixture.Status.Should().Be(FixtureStatus.Cancelled);
    }

    [Fact]
    public void ChangeStatusManually_ToCurrentStatusReportedByProvider_ShouldLockFromSync()
    {
        var fixture = CreateProviderFixture();
        fixture.ChangeStatus(FixtureStatus.Cancelled).IsSuccess.Should().BeTrue();

        var result = fixture.ChangeStatusManually(FixtureStatus.Cancelled);

        result.IsSuccess.Should().BeTrue();
        fixture.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public void ChangeStatusManually_OnDeletedFixture_ShouldFail()
    {
        var fixture = CreateProviderFixture();
        fixture.ChangeStatus(FixtureStatus.Cancelled).IsSuccess.Should().BeTrue();
        fixture.Delete();

        var result = fixture.ChangeStatusManually(FixtureStatus.Cancelled);

        result.Error.Should().Be(Errors.Fixture.Deleted);
        fixture.IsManuallyEdited.Should().BeFalse();
    }

    [Fact]
    public void ChangeStatus_FromCancelled_ShouldStayTerminalForProviderData()
    {
        var fixture = CreateProviderFixture();
        fixture.ChangeStatus(FixtureStatus.Cancelled).IsSuccess.Should().BeTrue();

        fixture.ChangeStatus(FixtureStatus.Scheduled).Error.Should().Be(Errors.Fixture.InvalidStatusTransition);
        fixture.ChangeStatus(FixtureStatus.Postponed).Error.Should().Be(Errors.Fixture.InvalidStatusTransition);
    }

    private static Fixture CreateManualFixture()
    {
        return Fixture.CreateManually(SportId, LeagueId, SeasonId, "Home vs Away", StartDate).Value;
    }

    private static Fixture CreateProviderFixture()
    {
        return Fixture.CreateFromProvider(
            SportId,
            LeagueId,
            SeasonId,
            "Home vs Away",
            StartDate,
            TestProviders.Ref("external-123", "provider-a")).Value;
    }

    private static Fixture CreateFinishedFixture()
    {
        var fixture = CreateManualFixture();
        fixture.ChangeStatus(FixtureStatus.Finished).IsSuccess.Should().BeTrue();
        return fixture;
    }
}
