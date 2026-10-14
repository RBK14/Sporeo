using FluentAssertions;
using NSubstitute;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtureDetails;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenueDetails;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Tests.Common;

public sealed class AdminDetailsQueryHandlerTests
{
    [Fact]
    public async Task GetAdminFixtureDetails_WhenMissing_ShouldReturnNotFound()
    {
        var fixtureId = FixtureId.New();
        var readStore = Substitute.For<IFixtureAdminReadStore>();
        readStore.GetAdminFixtureDetailsAsync(fixtureId, Arg.Any<CancellationToken>())
            .Returns((AdminFixtureDetailsReadModel?)null);

        var result = await new GetAdminFixtureDetailsQueryHandler(readStore)
            .Handle(new GetAdminFixtureDetailsQuery(fixtureId), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(Errors.Fixture.NotFoundCode);
    }

    [Fact]
    public async Task GetAdminLeagueDetails_WhenMissing_ShouldReturnNotFound()
    {
        var leagueId = LeagueId.New();
        var readStore = Substitute.For<ILeagueAdminReadStore>();
        readStore.GetAdminLeagueDetailsAsync(leagueId, Arg.Any<CancellationToken>())
            .Returns((AdminLeagueDetailsReadModel?)null);

        var result = await new GetAdminLeagueDetailsQueryHandler(readStore)
            .Handle(new GetAdminLeagueDetailsQuery(leagueId), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(Errors.League.NotFoundCode);
    }

    [Fact]
    public async Task GetAdminSportDetails_WhenMissing_ShouldReturnNotFound()
    {
        var sportId = SportId.New();
        var readStore = Substitute.For<ISportAdminReadStore>();
        readStore.GetAdminSportDetailsAsync(sportId, Arg.Any<CancellationToken>())
            .Returns((AdminSportDetailsReadModel?)null);

        var result = await new GetAdminSportDetailsQueryHandler(readStore)
            .Handle(new GetAdminSportDetailsQuery(sportId), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(Errors.Sport.NotFoundCode);
    }

    [Fact]
    public async Task GetAdminVenueDetails_WhenMissing_ShouldReturnNotFound()
    {
        var venueId = VenueId.New();
        var readStore = Substitute.For<IVenueAdminReadStore>();
        readStore.GetAdminVenueDetailsAsync(venueId, Arg.Any<CancellationToken>())
            .Returns((AdminVenueDetailsReadModel?)null);

        var result = await new GetAdminVenueDetailsQueryHandler(readStore)
            .Handle(new GetAdminVenueDetailsQuery(venueId), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(Errors.Venue.NotFoundCode);
    }

    [Theory]
    [InlineData("thesportsdb", false, SyncState.Synced)]
    [InlineData("thesportsdb", true, SyncState.ManuallyLocked)]
    [InlineData(null, true, SyncState.LocalOnly)]
    [InlineData(null, false, SyncState.LocalOnly)]
    public void SyncStateResolver_ShouldDeriveStateFromProviderAndManualEdit(
        string? providerName,
        bool isManuallyEdited,
        SyncState expected)
    {
        SyncStateResolver.Resolve(providerName, isManuallyEdited).Should().Be(expected);
    }
}
