// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
