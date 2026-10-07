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

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Commands;

public sealed class SyncFixturesBatchChunkCommandHandlerTests
{
    private static readonly Guid SportGuid = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid LeagueGuid = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Season ActiveSeason = Season.Create(LeagueId.FromValue(LeagueGuid), "2025-2026").Value;

    [Fact]
    public async Task Handle_WithPartialFixtureFailures_ShouldSucceedAndReportFailures()
    {
        var validFixture = CreateExternalFixture("valid-1");
        var invalidFixture = validFixture with
        {
            ExternalId = "invalid-1",
            Name = " "
        };

        var handler = CreateHandler(out var fixtureRepository, out _);

        var result = await handler.Handle(
            CreateChunkCommand([validFixture, invalidFixture]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Inserted.Should().Be(1);
        result.Value.Failed.Should().Be(1);
        result.Value.Status.Should().Be(SyncBatchStatus.PartialSuccess);
        result.Value.HasFailures.Should().BeTrue();
        fixtureRepository.Received(1).Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WithAllValidFixtures_ShouldReportNoFailures()
    {
        var fixture = CreateExternalFixture("1");

        var handler = CreateHandler(out var fixtureRepository, out _);

        var result = await handler.Handle(
            CreateChunkCommand([fixture]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.HasFailures.Should().BeFalse();
        result.Value.Status.Should().Be(SyncBatchStatus.Succeeded);
        result.Value.Inserted.Should().Be(1);
        fixtureRepository.Received(1).Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WithManuallyEditedFixture_ShouldSkip()
    {
        var existing = Fixture.CreateFromProvider(
            SportId.FromValue(SportGuid),
            LeagueId.FromValue(LeagueGuid),
            null,
            "Home vs Away",
            DateTimeOffset.UtcNow.AddDays(1),
            "TheSportsDB",
            "1").Value;
        existing.UpdateManually(
            SportId.FromValue(SportGuid),
            LeagueId.FromValue(LeagueGuid),
            "Manual",
            DateTimeOffset.UtcNow.AddDays(2));

        var fixtureRepository = Substitute.For<IFixtureRepository>();
        fixtureRepository.GetByExternalProviderIdsAsync(
                "TheSportsDB",
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns([existing]);

        var venueRepository = Substitute.For<IVenueRepository>();
        venueRepository.GetByExternalProviderIdsAsync(
                Arg.Any<string>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns([]);

        var handler = CreateHandler(fixtureRepository, venueRepository);

        var incoming = CreateExternalFixture("1") with { Name = "Provider Name", StartDate = DateTimeOffset.UtcNow.AddDays(3) };

        var result = await handler.Handle(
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

        var handler = CreateHandler(out var fixtureRepository, out _);

        var result = await handler.Handle(
            CreateChunkCommand([fixture, fixture with { Name = "Other" }]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Inserted.Should().Be(1);
        result.Value.Skipped.Should().Be(1);
        (result.Value.Inserted + result.Value.Updated + result.Value.Skipped + result.Value.Failed)
            .Should().Be(2);
        fixtureRepository.Received(1).Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WithMixedProvider_ShouldFailItem()
    {
        var fixture = CreateExternalFixture("1") with { ProviderName = "OtherProvider" };

        var handler = CreateHandler(out var fixtureRepository, out _);

        var result = await handler.Handle(
            CreateChunkCommand([fixture]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Failed.Should().Be(1);
        fixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_LookupUsesProviderNameAndProviderId()
    {
        var fixture = CreateExternalFixture("42");

        var fixtureRepository = Substitute.For<IFixtureRepository>();
        fixtureRepository.GetByExternalProviderIdsAsync(
                Arg.Any<string>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns([]);

        var venueRepository = Substitute.For<IVenueRepository>();
        venueRepository.GetByExternalProviderIdsAsync(
                Arg.Any<string>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns([]);

        var handler = CreateHandler(fixtureRepository, venueRepository);

        await handler.Handle(
            CreateChunkCommand([fixture]),
            CancellationToken.None);

        await fixtureRepository.Received(1).GetByExternalProviderIdsAsync(
            "TheSportsDB",
            Arg.Is<IEnumerable<string>>(ids => ids.Single() == "42"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithSoftDeletedFixture_ShouldSkipAndNotRecreate()
    {
        var handler = CreateHandler(out var fixtureRepository, out _);
        fixtureRepository.GetDeletedExternalProviderIdsAsync(
                "TheSportsDB",
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns(new HashSet<string> { "1" });

        var result = await handler.Handle(
            CreateChunkCommand([CreateExternalFixture("1"), CreateExternalFixture("2")]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Inserted.Should().Be(1);
        result.Value.Skipped.Should().Be(1);
        fixtureRepository.Received(1).Add(Arg.Is<Fixture>(fixture => fixture.ExternalProviderId == "2"));
    }

    [Fact]
    public async Task Handle_WithFixtureOfDeletedSeason_ShouldSkip()
    {
        var handler = CreateHandler(out var fixtureRepository, out _);
        var fixture = CreateExternalFixture("1") with { SeasonName = "2024-2025" };

        var result = await handler.Handle(
            CreateChunkCommand([fixture]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Skipped.Should().Be(1);
        fixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WithSoftDeletedVenue_ShouldNotRecreateVenue()
    {
        var handler = CreateHandler(out var fixtureRepository, out var venueRepository);
        venueRepository.GetDeletedExternalProviderIdsAsync(
                "TheSportsDB",
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns(new HashSet<string> { "venue-1" });
        var fixture = CreateExternalFixture("1") with
        {
            Venue = new ExternalFixtureVenueDto("TheSportsDB", "venue-1", "Old Trafford", null, null, null, null, null)
        };

        var result = await handler.Handle(
            CreateChunkCommand([fixture]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Inserted.Should().Be(1);
        venueRepository.DidNotReceive().Add(Arg.Any<Venue>());
        fixtureRepository.Received(1).Add(Arg.Is<Fixture>(created => created.VenueId == null));
    }

    [Fact]
    public async Task Handle_WhenLeagueLockIsBusy_ShouldFailWithoutTouchingFixtures()
    {
        var fixtureRepository = Substitute.For<IFixtureRepository>();
        var catalogLock = CreateCatalogLock();
        catalogLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Locking.ResourceBusy));
        var handler = CreateHandler(fixtureRepository, Substitute.For<IVenueRepository>(), catalogLock: catalogLock);

        var result = await handler.Handle(CreateChunkCommand([CreateExternalFixture("1")]), CancellationToken.None);

        result.Error.Should().Be(Errors.Locking.ResourceBusy);
        await fixtureRepository.DidNotReceiveWithAnyArgs().GetByExternalProviderIdsAsync(default!, default!, default);
        fixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WhenLeagueWasDeletedBeforeLockWasAcquired_ShouldSkipWholeChunk()
    {
        var fixtureRepository = Substitute.For<IFixtureRepository>();
        var leagueRepository = Substitute.For<ILeagueRepository>();
        leagueRepository.GetByIdAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>()).Returns((League?)null);
        var handler = CreateHandler(fixtureRepository, Substitute.For<IVenueRepository>(), leagueRepository);

        var result = await handler.Handle(
            CreateChunkCommand([CreateExternalFixture("1"), CreateExternalFixture("2")]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Skipped.Should().Be(2);
        result.Value.Inserted.Should().Be(0);
        fixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_WhenSeasonWasDeletedAfterBatchStarted_ShouldSkipItsFixtures()
    {
        var handler = CreateHandler(out var fixtureRepository, out _, activeSeasons: []);

        var result = await handler.Handle(CreateChunkCommand([CreateExternalFixture("1")]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Skipped.Should().Be(1);
        fixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    [Fact]
    public async Task Handle_ShouldLockLeagueThenMappedVenuesBeforeLoadingThem()
    {
        var venueId = VenueId.New();
        var catalogLock = CreateCatalogLock();
        var handler = CreateHandler(out _, out var venueRepository, catalogLock: catalogLock);
        venueRepository.GetIdsByExternalProviderIdsAsync("TheSportsDB", Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns([venueId]);
        var fixture = CreateExternalFixture("1") with
        {
            Venue = new ExternalFixtureVenueDto("TheSportsDB", "venue-1", "Old Trafford", null, null, null, null, null)
        };

        var result = await handler.Handle(CreateChunkCommand([fixture]), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        Received.InOrder(() =>
        {
            catalogLock.AcquireLeaguesAsync(
                Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == LeagueId.FromValue(LeagueGuid)),
                LockPurpose.Synchronization,
                Arg.Any<CancellationToken>());
            catalogLock.AcquireVenuesAsync(
                Arg.Is<IEnumerable<VenueId>>(ids => ids.Single() == venueId),
                LockPurpose.Synchronization,
                Arg.Any<CancellationToken>());
            venueRepository.GetByExternalProviderIdsAsync("TheSportsDB", Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Handle_WhenVenueLockIsBusy_ShouldFailWithoutTouchingFixtures()
    {
        var catalogLock = CreateCatalogLock();
        catalogLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Locking.ResourceBusy));
        var handler = CreateHandler(out var fixtureRepository, out _, catalogLock: catalogLock);

        var result = await handler.Handle(CreateChunkCommand([CreateExternalFixture("1")]), CancellationToken.None);

        result.Error.Should().Be(Errors.Locking.ResourceBusy);
        fixtureRepository.DidNotReceive().Add(Arg.Any<Fixture>());
    }

    private static ICatalogLock CreateCatalogLock()
    {
        var catalogLock = Substitute.For<ICatalogLock>();
        catalogLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        catalogLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        return catalogLock;
    }

    private static SyncFixturesBatchChunkCommand CreateChunkCommand(
        IReadOnlyList<ExternalFixtureDto> fixtures) =>
        new(
            "TheSportsDB",
            SportId.FromValue(SportGuid),
            LeagueId.FromValue(LeagueGuid),
            new Dictionary<string, SeasonId> { ["2025-2026"] = ActiveSeason.Id },
            fixtures);

    private static ExternalFixtureDto CreateExternalFixture(string externalId) =>
        new(
            "TheSportsDB",
            externalId,
            "Home vs Away",
            "2025-2026",
            DateTimeOffset.UtcNow.AddDays(1),
            FixtureStatus.Scheduled,
            null);

    private static SyncFixturesBatchChunkCommandHandler CreateHandler(
        out IFixtureRepository fixtureRepository,
        out IVenueRepository venueRepository,
        IReadOnlyList<Season>? activeSeasons = null,
        ICatalogLock? catalogLock = null)
    {
        fixtureRepository = Substitute.For<IFixtureRepository>();
        fixtureRepository.GetByExternalProviderIdsAsync(
                Arg.Any<string>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns([]);

        fixtureRepository.GetDeletedExternalProviderIdsAsync(
                Arg.Any<string>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>());

        venueRepository = Substitute.For<IVenueRepository>();
        venueRepository.GetByExternalProviderIdsAsync(
                Arg.Any<string>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns([]);
        venueRepository.GetDeletedExternalProviderIdsAsync(
                Arg.Any<string>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>());
        venueRepository.GetIdsByExternalProviderIdsAsync(
                Arg.Any<string>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns([]);

        var seasonRepository = Substitute.For<ISeasonRepository>();
        seasonRepository.GetByLeagueIdAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>())
            .Returns((activeSeasons ?? [ActiveSeason]).ToList());

        return CreateHandler(fixtureRepository, venueRepository, seasonRepository: seasonRepository, catalogLock: catalogLock);
    }

    private static SyncFixturesBatchChunkCommandHandler CreateHandler(
        IFixtureRepository fixtureRepository,
        IVenueRepository venueRepository,
        ILeagueRepository? leagueRepository = null,
        ISeasonRepository? seasonRepository = null,
        ICatalogLock? catalogLock = null)
    {
        if (leagueRepository is null)
        {
            leagueRepository = Substitute.For<ILeagueRepository>();
            leagueRepository.GetByIdAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>())
                .Returns(League.CreateManually(SportId.FromValue(SportGuid), "Premier League", null).Value);
        }

        if (seasonRepository is null)
        {
            seasonRepository = Substitute.For<ISeasonRepository>();
            seasonRepository.GetByLeagueIdAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>())
                .Returns([ActiveSeason]);
        }

        catalogLock ??= CreateCatalogLock();

        return new SyncFixturesBatchChunkCommandHandler(
            fixtureRepository,
            venueRepository,
            leagueRepository,
            seasonRepository,
            catalogLock,
            NullLogger<SyncFixturesBatchChunkCommandHandler>.Instance);
    }
}
