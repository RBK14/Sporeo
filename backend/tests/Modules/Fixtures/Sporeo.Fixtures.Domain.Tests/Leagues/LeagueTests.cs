using FluentAssertions;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Leagues.Events;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using LeagueAggregate = Sporeo.Fixtures.Domain.Leagues.League;

namespace Sporeo.Fixtures.Domain.Tests.League;

public class LeagueTests
{
    private static SportId SportId => SportId.FromValue(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    [Fact]
    public void CreateManually_ShouldCreateLeague()
    {
        var result = LeagueAggregate.CreateManually(SportId, "Premier League", "England");

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Premier League");
        result.Value.Country.Should().Be("England");
        result.Value.SportId.Should().Be(SportId);
        result.Value.IsManuallyEdited.Should().BeTrue();
        result.Value.ExternalProviderName.Should().BeNull();
        result.Value.ExternalProviderId.Should().BeNull();
    }

    [Fact]
    public void CreateManually_WithEmptyName_ShouldFail()
    {
        var result = LeagueAggregate.CreateManually(SportId, "  ", "England");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.League.EmptyName);
    }

    [Fact]
    public void CreateFromProvider_ShouldPersistProviderMetadata()
    {
        var result = LeagueAggregate.CreateFromProvider(
            SportId,
            "Premier League",
            "England",
            "ProviderA",
            "external-123");

        result.IsSuccess.Should().BeTrue();
        result.Value.IsManuallyEdited.Should().BeFalse();
        result.Value.ExternalProviderName.Should().Be("ProviderA");
        result.Value.ExternalProviderId.Should().Be("external-123");
    }

    [Theory]
    [InlineData("", "external-123")]
    [InlineData("ProviderA", "")]
    public void CreateFromProvider_WithMissingProviderData_ShouldFail(string providerName, string providerId)
    {
        var result = LeagueAggregate.CreateFromProvider(
            SportId,
            "Premier League",
            "England",
            providerName,
            providerId);

        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void SyncExternalData_FromProviderLeague_ShouldUpdateCoreFields()
    {
        var league = CreateProviderLeague();
        var updatedSportId = SportId.FromValue(Guid.Parse("22222222-2222-2222-2222-222222222222"));

        var result = league.SyncExternalData("Updated League", "Poland", updatedSportId);

        result.IsSuccess.Should().BeTrue();
        league.Name.Should().Be("Updated League");
        league.Country.Should().Be("Poland");
        league.SportId.Should().Be(updatedSportId);
    }

    [Fact]
    public void SyncExternalData_WhenManuallyEdited_ShouldFail()
    {
        var league = CreateManualLeague();

        var result = league.SyncExternalData("Provider Update", "England", SportId);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.League.LockedForSync);
    }

    [Fact]
    public void UpdateManually_ShouldUpdateNameAndCountryKeepSportAndLockSync()
    {
        var league = CreateProviderLeague();

        var result = league.UpdateManually("Manual League", "Spain");

        result.IsSuccess.Should().BeTrue();
        league.Name.Should().Be("Manual League");
        league.Country.Should().Be("Spain");
        league.SportId.Should().Be(SportId);
        league.IsManuallyEdited.Should().BeTrue();
        league.SyncExternalData("Provider Update", "England", SportId).Error.Should().Be(Errors.League.LockedForSync);
    }

    [Fact]
    public void ChangeMonitoringStatus_ToCurrentState_ShouldBeNoOp()
    {
        var league = CreateProviderLeague();
        league.ClearDomainEvents();

        var result = league.ChangeMonitoringStatus(true);

        result.IsSuccess.Should().BeTrue();
        league.IsMonitored.Should().BeTrue();
        league.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void ChangeMonitoringStatus_Enabling_ShouldRequestInitialSync()
    {
        var league = LeagueAggregate.CreateFromProvider(SportId, "Premier League", "England", "ProviderA", "external-123", isMonitored: false).Value;

        var result = league.ChangeMonitoringStatus(true);

        result.IsSuccess.Should().BeTrue();
        league.IsMonitored.Should().BeTrue();
        league.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<LeagueMonitoringEnabledDomainEvent>();
    }

    [Fact]
    public void ChangeMonitoringStatus_EnablingManuallyCreatedLeague_ShouldFail()
    {
        var league = CreateManualLeague();

        var result = league.ChangeMonitoringStatus(true);

        result.Error.Should().Be(Errors.League.NotLinkedToProvider);
        league.IsMonitored.Should().BeFalse();
        league.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void ChangeMonitoringStatus_DisablingDeletedLeague_ShouldSucceed()
    {
        var league = CreateProviderLeague();
        league.Delete().IsSuccess.Should().BeTrue();

        league.ChangeMonitoringStatus(false).IsSuccess.Should().BeTrue();
        league.ChangeMonitoringStatus(true).Error.Should().Be(Errors.League.Deleted);
    }

    [Fact]
    public void HasProviderIdentity_ShouldMatchExactProviderNameAndId()
    {
        var league = CreateProviderLeague();

        league.HasProviderIdentity("ProviderA", "external-123").Should().BeTrue();
        league.HasProviderIdentity("providera", "external-123").Should().BeFalse();
        league.HasProviderIdentity("ProviderA", "external-999").Should().BeFalse();
        CreateManualLeague().HasProviderIdentity("ProviderA", "external-123").Should().BeFalse();
    }

    [Fact]
    public void Delete_ShouldBeIdempotent()
    {
        var league = CreateManualLeague();

        league.Delete().IsSuccess.Should().BeTrue();
        var secondDelete = league.Delete();

        secondDelete.IsSuccess.Should().BeTrue();
        league.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Delete_ShouldStopMonitoring()
    {
        var league = CreateProviderLeague();
        league.IsMonitored.Should().BeTrue();

        var result = league.Delete();

        result.IsSuccess.Should().BeTrue();
        league.IsDeleted.Should().BeTrue();
        league.IsMonitored.Should().BeFalse();
    }

    [Fact]
    public void DeletedLeague_ShouldBlockBusinessMutations()
    {
        var league = CreateManualLeague();
        league.Delete().IsSuccess.Should().BeTrue();

        league.SyncExternalData("Updated", "England", SportId).Error.Should().Be(Errors.League.Deleted);
        league.UpdateManually("Updated", "England").Error.Should().Be(Errors.League.Deleted);
    }

    [Fact]
    public void UnlockForSync_ShouldAllowExternalSyncAgain()
    {
        var league = CreateProviderLeague();
        league.UpdateManually("Corrected", "England").IsSuccess.Should().BeTrue();

        var unlock = league.UnlockForSync();

        unlock.IsSuccess.Should().BeTrue();
        league.IsManuallyEdited.Should().BeFalse();
        league.SyncExternalData("Provider Update", "England", SportId).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void UnlockForSync_ForManuallyCreatedLeague_ShouldFail()
    {
        var league = CreateManualLeague();

        var result = league.UnlockForSync();

        result.Error.Should().Be(Errors.League.NotLinkedToProvider);
        league.IsManuallyEdited.Should().BeTrue();
    }

    private static LeagueAggregate CreateManualLeague()
    {
        return LeagueAggregate.CreateManually(SportId, "Premier League", "England").Value;
    }

    private static LeagueAggregate CreateProviderLeague()
    {
        return LeagueAggregate.CreateFromProvider(
            SportId,
            "Premier League",
            "England",
            "ProviderA",
            "external-123").Value;
    }
}
