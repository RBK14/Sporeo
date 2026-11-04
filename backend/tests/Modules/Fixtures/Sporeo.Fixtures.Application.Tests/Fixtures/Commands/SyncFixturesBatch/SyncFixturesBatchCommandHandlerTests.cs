using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Commands;

public sealed class SyncFixturesBatchChunkCommandHandlerTests
{
    private const string Provider = "thesportsdb";
    private static readonly Guid SportGuid = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid LeagueGuid = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Season ActiveSeason = Season.Create(LeagueId.FromValue(LeagueGuid), "2025-2026").Value;

    [Fact]
    public async Task Handle_WithPartialFixtureFailures_ShouldSucceedAndReportFailures()
    {
        var validFixture = CreateExternalFixture("valid-1");
        var invalidFixture = validFixture with
        {
            ProviderId = "invalid-1",
            Name = " "
        };

        var context = new TestContext();

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([validFixture, invalidFixture]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Inserted.Should().Be(1);
        result.Value.Failed.Should().Be(1);
        result.Value.Status.Should().Be(SyncBatchStatus.PartialSuccess);
        result.Value.HasFailures.Should().BeTrue();
        context.FixtureRepository.Received(1).Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WithAllValidFixtures_ShouldReportNoFailures()
    {
        var context = new TestContext();

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([CreateExternalFixture("1")]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.HasFailures.Should().BeFalse();
        result.Value.Status.Should().Be(SyncBatchStatus.Succeeded);
        result.Value.Inserted.Should().Be(1);
        context.FixtureRepository.Received(1).Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WithExistingFixture_ShouldUpdateTheFixtureLoadedByItsInternalId()
    {
        var existing = CreateExistingFixture("1");
        var context = new TestContext();
        context.WithExistingFixtures(existing);

        var incoming = CreateExternalFixture("1") with { Name = "Provider Name" };

        var result = await context.CreateHandler().Handle(CreateChunkCommand([incoming]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Updated.Should().Be(1);
        existing.Name.Should().Be("Provider Name");
        await context.FixtureRepository.Received(1).GetByIdsAsync(
            Arg.Is<IEnumerable<FixtureId>>(ids => ids.Single() == existing.Id),
            Arg.Any<CancellationToken>());
        context.FixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WithLiveFixtureAndUnknownStatus_ShouldUpdateItToUnknown()
    {
        var existing = CreateExistingFixture("1", FixtureStatus.Live);
        var context = new TestContext();
        context.WithExistingFixtures(existing);

        var incoming = CreateExternalFixture("1") with { Status = FixtureStatus.Unknown };

        var result = await context.CreateHandler().Handle(CreateChunkCommand([incoming]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Updated.Should().Be(1);
        result.Value.Failed.Should().Be(0);
        existing.Status.Should().Be(FixtureStatus.Unknown);
    }

    [Fact]
    public async Task Handle_WithManuallyEditedFixture_ShouldSkip()
    {
        var existing = CreateExistingFixture("1");
        existing.CorrectManually("Manual", DateTimeOffset.UtcNow.AddDays(2), venueId: null);

        var context = new TestContext();
        context.WithExistingFixtures(existing);

        var incoming = CreateExternalFixture("1") with { Name = "Provider Name", StartDate = DateTimeOffset.UtcNow.AddDays(3) };

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([incoming]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Skipped.Should().Be(1);
        result.Value.Updated.Should().Be(0);
        result.Value.Status.Should().Be(SyncBatchStatus.PartialSuccess);
        existing.Name.Should().Be("Manual");
    }

    [Fact]
    public async Task Handle_WithDuplicateProviderIds_ShouldSkipDuplicates()
    {
        var fixture = CreateExternalFixture("1");
        var context = new TestContext();

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([fixture, fixture with { Name = "Other" }]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Inserted.Should().Be(1);
        result.Value.Skipped.Should().Be(1);
        (result.Value.Inserted + result.Value.Updated + result.Value.Skipped + result.Value.Failed)
            .Should().Be(2);
        context.FixtureRepository.Received(1).Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WithMixedProvider_ShouldFailItem()
    {
        var fixture = CreateExternalFixture("1") with { ProviderKey = TestProviders.Key("other-provider") };
        var context = new TestContext();

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([fixture]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Failed.Should().Be(1);
        context.FixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_ShouldTranslateProviderIdsThroughTheResolver()
    {
        var fixture = CreateExternalFixture("42") with
        {
            Venue = new ExternalProviderFixtureVenueDto(TestProviders.Key(Provider), "venue-7", "Old Trafford", null, null, null, null, null)
        };
        var context = new TestContext();

        await context.CreateHandler().Handle(CreateChunkCommand([fixture]), CancellationToken.None);

        await context.Resolver.Received(1).ResolveFixturesAsync(
            TestProviders.Key(Provider),
            Arg.Is<IEnumerable<string>>(ids => ids.Single() == "42"),
            Arg.Any<CancellationToken>());
        await context.Resolver.Received(1).ResolveVenuesAsync(
            TestProviders.Key(Provider),
            Arg.Is<IEnumerable<string>>(ids => ids.Single() == "venue-7"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithSoftDeletedFixture_ShouldSkipAndNotRecreate()
    {
        var context = new TestContext();
        context.ResolvedFixtures["1"] = new ResolvedId<FixtureId>(FixtureId.New(), IsDeleted: true);

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([CreateExternalFixture("1"), CreateExternalFixture("2")]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Inserted.Should().Be(1);
        result.Value.Skipped.Should().Be(1);
        context.FixtureRepository.Received(1).Add(Arg.Is<Fixture>(fixture => fixture.ExternalProviderId == "2"));
        await context.FixtureRepository.Received(1).GetByIdsAsync(
            Arg.Is<IEnumerable<FixtureId>>(ids => !ids.Any()),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenResolvedFixtureIsGoneOnLoad_ShouldTreatItAsDeletedAndNotRecreate()
    {
        var context = new TestContext();
        context.ResolvedFixtures["1"] = new ResolvedId<FixtureId>(FixtureId.New(), IsDeleted: false);

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([CreateExternalFixture("1")]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Skipped.Should().Be(1);
        context.FixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WithFixtureOfDeletedSeason_ShouldSkip()
    {
        var context = new TestContext();
        var fixture = CreateExternalFixture("1") with { SeasonName = "2024-2025" };

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([fixture]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Skipped.Should().Be(1);
        context.FixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WithSoftDeletedVenue_ShouldNotLockOrRecreateVenue()
    {
        var context = new TestContext();
        context.ResolvedVenues["venue-1"] = new ResolvedId<VenueId>(VenueId.New(), IsDeleted: true);
        var fixture = CreateExternalFixture("1") with
        {
            Venue = new ExternalProviderFixtureVenueDto(TestProviders.Key(Provider), "venue-1", "Old Trafford", null, null, null, null, null)
        };

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([fixture]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Inserted.Should().Be(1);
        context.VenueRepository.DidNotReceive().Add(Arg.Any<Venue>());
        context.FixtureRepository.Received(1).Add(Arg.Is<Fixture>(created => created.VenueId == null));
        await context.AggregateLock.Received(1).AcquireVenuesAsync(
            Arg.Is<IEnumerable<VenueId>>(ids => !ids.Any()),
            LockPurpose.Synchronization,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenVenueWasDeletedBetweenResolveAndLock_ShouldNotRecreateVenue()
    {
        var context = new TestContext();
        context.ResolvedVenues["venue-1"] = new ResolvedId<VenueId>(VenueId.New(), IsDeleted: false);
        var fixture = CreateExternalFixture("1") with
        {
            Venue = new ExternalProviderFixtureVenueDto(TestProviders.Key(Provider), "venue-1", "Old Trafford", null, null, null, null, null)
        };

        var result = await context.CreateHandler().Handle(CreateChunkCommand([fixture]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Inserted.Should().Be(1);
        context.VenueRepository.DidNotReceive().Add(Arg.Any<Venue>());
        context.FixtureRepository.Received(1).Add(Arg.Is<Fixture>(created => created.VenueId == null));
    }

    [Fact]
    public async Task Handle_WithExistingVenue_ShouldAssignItsInternalIdToTheFixture()
    {
        var venue = Venue.CreateFromProvider("Old Trafford", TestProviders.Ref("venue-1", Provider), null, null).Value;
        var context = new TestContext();
        context.ResolvedVenues["venue-1"] = new ResolvedId<VenueId>(venue.Id, IsDeleted: false);
        context.VenueRepository.GetByIdsAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<CancellationToken>())
            .Returns([venue]);
        var fixture = CreateExternalFixture("1") with
        {
            Venue = new ExternalProviderFixtureVenueDto(TestProviders.Key(Provider), "venue-1", "Old Trafford", null, null, null, null, null)
        };

        var result = await context.CreateHandler().Handle(CreateChunkCommand([fixture]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.VenueRepository.DidNotReceive().Add(Arg.Any<Venue>());
        context.FixtureRepository.Received(1).Add(Arg.Is<Fixture>(created => created.VenueId == venue.Id));
    }

    [Fact]
    public async Task Handle_WhenLeagueLockIsBusy_ShouldFailWithoutTouchingFixtures()
    {
        var context = new TestContext();
        context.AggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Locking.ResourceBusy));

        var result = await context.CreateHandler().Handle(CreateChunkCommand([CreateExternalFixture("1")]), CancellationToken.None);

        result.Error.Should().Be(Errors.Locking.ResourceBusy);
        await context.Resolver.DidNotReceiveWithAnyArgs().ResolveFixturesAsync(default!, default!, default);
        context.FixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WhenLeagueWasDeletedBeforeLockWasAcquired_ShouldSkipWholeChunk()
    {
        var context = new TestContext();
        context.LeagueRepository.GetByIdAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>()).Returns((League?)null);

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([CreateExternalFixture("1"), CreateExternalFixture("2")]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Skipped.Should().Be(2);
        result.Value.Inserted.Should().Be(0);
        context.FixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WhenSeasonWasDeletedAfterBatchStarted_ShouldSkipItsFixtures()
    {
        var context = new TestContext();
        context.SeasonRepository.GetByLeagueIdAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>())
            .Returns([]);

        var result = await context.CreateHandler().Handle(CreateChunkCommand([CreateExternalFixture("1")]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Skipped.Should().Be(1);
        context.FixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_ShouldLockLeagueThenResolvedVenuesBeforeLoadingThem()
    {
        var venueId = VenueId.New();
        var context = new TestContext();
        context.ResolvedVenues["venue-1"] = new ResolvedId<VenueId>(venueId, IsDeleted: false);
        var fixture = CreateExternalFixture("1") with
        {
            Venue = new ExternalProviderFixtureVenueDto(TestProviders.Key(Provider), "venue-1", "Old Trafford", null, null, null, null, null)
        };

        var result = await context.CreateHandler().Handle(CreateChunkCommand([fixture]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        Received.InOrder(() =>
        {
            context.AggregateLock.AcquireLeaguesAsync(
                Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == LeagueId.FromValue(LeagueGuid)),
                LockPurpose.Synchronization,
                Arg.Any<CancellationToken>());
            context.Resolver.ResolveVenuesAsync(TestProviders.Key(Provider), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>());
            context.AggregateLock.AcquireVenuesAsync(
                Arg.Is<IEnumerable<VenueId>>(ids => ids.Single() == venueId),
                LockPurpose.Synchronization,
                Arg.Any<CancellationToken>());
            context.VenueRepository.GetByIdsAsync(
                Arg.Is<IEnumerable<VenueId>>(ids => ids.Single() == venueId),
                Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Handle_WhenVenueLockIsBusy_ShouldFailWithoutTouchingFixtures()
    {
        var context = new TestContext();
        context.AggregateLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Locking.ResourceBusy));

        var result = await context.CreateHandler().Handle(CreateChunkCommand([CreateExternalFixture("1")]), CancellationToken.None);

        result.Error.Should().Be(Errors.Locking.ResourceBusy);
        context.FixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_VenueWithoutIdMatchingOneKnownVenueByName_ShouldLinkFixtureToThatVenue()
    {
        var venue = Venue.CreateFromProvider("Old Trafford", TestProviders.Ref("venue-1", Provider), null, null).Value;
        var context = new TestContext();
        context.VenueCandidates.Add(new VenueNameCandidate(venue.Id, "venue-1", "Old Trafford", null, IsDeleted: false));
        context.VenueRepository.GetByIdsAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<CancellationToken>())
            .Returns([venue]);
        var fixture = CreateExternalFixture("1") with { Venue = VenueWithoutId("Old Trafford") };

        var result = await context.CreateHandler().Handle(CreateChunkCommand([fixture]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.VenueRepository.DidNotReceive().Add(Arg.Any<Venue>());
        context.FixtureRepository.Received(1).Add(Arg.Is<Fixture>(created => created.VenueId == venue.Id));
    }

    [Fact]
    public async Task Handle_VenueWithoutIdAndNoNameMatch_ShouldCreateVenueUnderFallbackKey()
    {
        var context = new TestContext();
        Venue? added = null;
        context.VenueRepository.When(repository => repository.Add(Arg.Any<Venue>()))
            .Do(call => added = call.Arg<Venue>());
        var fixture = CreateExternalFixture("1") with { Venue = VenueWithoutId("Old Trafford") };

        var result = await context.CreateHandler().Handle(CreateChunkCommand([fixture]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        added.Should().NotBeNull();
        added!.ExternalProviderId.Should().Be(VenueFallbackKey.From("Old Trafford"));
        context.FixtureRepository.Received(1).Add(Arg.Is<Fixture>(created => created.VenueId == added!.Id));
    }

    [Fact]
    public async Task Handle_TwoFixturesOneVenueWithIdOneWithoutIdSameName_ShouldUseOneVenueForBoth()
    {
        var context = new TestContext();
        Venue? added = null;
        context.VenueRepository.When(repository => repository.Add(Arg.Any<Venue>()))
            .Do(call => added = call.Arg<Venue>());
        var withId = CreateExternalFixture("1") with
        {
            Venue = new ExternalProviderFixtureVenueDto(TestProviders.Key(Provider), "16202", "Campos de Sport de El Sardinero", null, null, null, null, null)
        };
        var withoutId = CreateExternalFixture("2") with
        {
            Venue = VenueWithoutId("  campos de sport  de el SARDINERO ")
        };

        var result = await context.CreateHandler().Handle(
            CreateChunkCommand([withId, withoutId]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.VenueRepository.Received(1).Add(Arg.Any<Venue>());
        added.Should().NotBeNull();
        added!.ExternalProviderId.Should().Be("16202");
        context.FixtureRepository.Received(2).Add(Arg.Is<Fixture>(created => created.VenueId == added!.Id));
    }

    [Fact]
    public async Task Handle_VenueWithoutIdWhoseOnlyNameMatchIsDeleted_ShouldNotCreateVenueNorLinkFixture()
    {
        var context = new TestContext();
        context.VenueCandidates.Add(new VenueNameCandidate(VenueId.New(), "venue-1", "Old Trafford", null, IsDeleted: true));
        var fixture = CreateExternalFixture("1") with { Venue = VenueWithoutId("Old Trafford") };

        var result = await context.CreateHandler().Handle(CreateChunkCommand([fixture]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Inserted.Should().Be(1);
        context.VenueRepository.DidNotReceive().Add(Arg.Any<Venue>());
        context.FixtureRepository.Received(1).Add(Arg.Is<Fixture>(created => created.VenueId == null));
    }

    private static ExternalProviderFixtureVenueDto VenueWithoutId(string name) =>
        new(TestProviders.Key(Provider), null, name, null, null, null, null, null);

    private static SyncFixturesBatchChunkCommand CreateChunkCommand(
        IReadOnlyList<ExternalProviderFixtureDto> fixtures) =>
        new(
            TestProviders.Key(Provider),
            SportId.FromValue(SportGuid),
            LeagueId.FromValue(LeagueGuid),
            new Dictionary<string, SeasonId> { ["2025-2026"] = ActiveSeason.Id },
            fixtures);

    private static ExternalProviderFixtureDto CreateExternalFixture(string providerId) =>
        new(
            TestProviders.Key(Provider),
            providerId,
            "Home vs Away",
            "2025-2026",
            DateTimeOffset.UtcNow.AddDays(1),
            FixtureStatus.Scheduled,
            null);

    private static Fixture CreateExistingFixture(string providerId, FixtureStatus status = FixtureStatus.Scheduled) =>
        Fixture.CreateFromProvider(
            SportId.FromValue(SportGuid),
            LeagueId.FromValue(LeagueGuid),
            null,
            "Home vs Away",
            DateTimeOffset.UtcNow.AddDays(1),
            TestProviders.Ref(providerId, Provider),
            status).Value;

    private sealed class TestContext
    {
        public TestContext()
        {
            FixtureRepository.GetByIdsAsync(Arg.Any<IEnumerable<FixtureId>>(), Arg.Any<CancellationToken>())
                .Returns([]);
            VenueRepository.GetByIdsAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<CancellationToken>())
                .Returns([]);

            Resolver.ResolveFixturesAsync(Arg.Any<ExternalProviderKey>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
                .Returns(_ => ResolvedFixtures);
            Resolver.ResolveVenuesAsync(Arg.Any<ExternalProviderKey>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
                .Returns(_ => ResolvedVenues);
            Resolver.ResolveVenuesByNameAsync(Arg.Any<ExternalProviderKey>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
                .Returns(_ => VenueCandidates);

            LeagueRepository.GetByIdAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>())
                .Returns(League.CreateManually(SportId.FromValue(SportGuid), "Premier League", null).Value);
            SeasonRepository.GetByLeagueIdAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>())
                .Returns([ActiveSeason]);

            AggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
                .Returns(Result.Success());
            AggregateLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
                .Returns(Result.Success());
        }

        public IFixtureRepository FixtureRepository { get; } = Substitute.For<IFixtureRepository>();

        public IVenueRepository VenueRepository { get; } = Substitute.For<IVenueRepository>();

        public ILeagueRepository LeagueRepository { get; } = Substitute.For<ILeagueRepository>();

        public ISeasonRepository SeasonRepository { get; } = Substitute.For<ISeasonRepository>();

        public IExternalProviderIdResolver Resolver { get; } = Substitute.For<IExternalProviderIdResolver>();

        public IAggregateLock AggregateLock { get; } = Substitute.For<IAggregateLock>();

        public Dictionary<string, ResolvedId<FixtureId>> ResolvedFixtures { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, ResolvedId<VenueId>> ResolvedVenues { get; } = new(StringComparer.Ordinal);

        public List<VenueNameCandidate> VenueCandidates { get; } = [];

        public void WithExistingFixtures(params Fixture[] fixtures)
        {
            foreach (var fixture in fixtures)
                ResolvedFixtures[fixture.ExternalProviderId!] = new ResolvedId<FixtureId>(fixture.Id, IsDeleted: false);

            FixtureRepository.GetByIdsAsync(Arg.Any<IEnumerable<FixtureId>>(), Arg.Any<CancellationToken>())
                .Returns(fixtures);
        }

        public SyncFixturesBatchChunkCommandHandler CreateHandler() =>
            new(
                FixtureRepository,
                VenueRepository,
                LeagueRepository,
                SeasonRepository,
                Resolver,
                AggregateLock,
                NullLogger<SyncFixturesBatchChunkCommandHandler>.Instance);
    }
}
