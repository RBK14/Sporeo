// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Fixtures.Application.Common.ExternalProviders;
using Sporeo.Fixtures.Application.Common.ExternalProviders.GetExternalProviders;
using Sporeo.Fixtures.Application.Common.ReadModels;

namespace Sporeo.Fixtures.Application.Tests.Common.ExternalProviders;

public sealed class KnownExternalProvidersTests
{
    [Fact]
    public void TheSportsDb_ShouldUseAStableKeyAndItsDisplayName()
    {
        KnownExternalProviders.TheSportsDb.Key.Value.Should().Be("thesportsdb");
        KnownExternalProviders.TheSportsDb.DisplayName.Should().Be("TheSportsDB");
        KnownExternalProviders.All.Should().ContainSingle().Which.Should().Be(KnownExternalProviders.TheSportsDb);
    }

    [Theory]
    [InlineData("thesportsdb", true)]
    [InlineData("TheSportsDB", false)]
    [InlineData("sportsdb", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsKnown_ShouldMatchKeysExactly(string? key, bool expected)
    {
        KnownExternalProviders.IsKnown(key).Should().Be(expected);
    }

    [Fact]
    public void ReadModel_ShouldTakeTheDisplayNameFromTheProviderKey()
    {
        ExternalProviderReadModel.From("thesportsdb", "4328")
            .Should().Be(new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "4328"));
    }

    [Fact]
    public void ReadModel_ForADifferentlyCasedStoredKey_ShouldNormalizeIt()
    {
        ExternalProviderReadModel.From("TheSportsDB", "4328")
            .Should().Be(new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "4328"));
    }

    [Fact]
    public void ReadModel_ForAProviderNoLongerSupported_ShouldFallBackToTheKey()
    {
        ExternalProviderReadModel.From("retired-provider", "1")
            .Should().Be(new ExternalProviderReadModel("retired-provider", "retired-provider", "1"));
    }

    [Fact]
    public void ReadModel_ForALocalRecord_ShouldBeNull()
    {
        ExternalProviderReadModel.From(null, null).Should().BeNull();
        ExternalProviderReadModel.From("thesportsdb", null).Should().BeNull();
    }

    [Fact]
    public async Task GetExternalProviders_ShouldReturnEverySupportedProvider()
    {
        var result = await new GetExternalProvidersQueryHandler().Handle(new GetExternalProvidersQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Equal(KnownExternalProviders.All);
    }
}
