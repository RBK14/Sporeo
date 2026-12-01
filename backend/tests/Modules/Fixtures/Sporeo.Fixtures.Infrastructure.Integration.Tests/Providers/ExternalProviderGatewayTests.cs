// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Leagues.ReadModels;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Integration.Providers;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Infrastructure.Integration.Tests.Providers;

public sealed class ExternalProviderGatewayTests
{
    private static readonly LeagueId LeagueId = LeagueId.FromValue(Guid.Parse("4f5b4c8e-0d7a-4c55-9d6e-3f1a2b3c4d5e"));

    private static readonly IReadOnlyList<ExternalProviderFixtureDto> Fixtures =
    [
        new(TestProviders.Key(), "1", "Home vs Away", "2025-2026", DateTimeOffset.UtcNow, FixtureStatus.Scheduled, null)
    ];

    [Fact]
    public async Task FetchShortTerm_ShouldCallTheLeagueProviderWithItsProviderLeagueId()
    {
        var client = new FakeProviderClient("thesportsdb", Result.Success(Fixtures));
        var gateway = CreateGateway(new LeagueExternalProviderDataReadModel("thesportsdb", "4328"), client);

        var result = await gateway.FetchShortTermFixturesAsync(LeagueId);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeSameAs(Fixtures);
        client.Calls.Should().Equal("short:4328");
    }

    [Fact]
    public async Task FetchLongTerm_ShouldPassTheSeasonNameUnchanged()
    {
        var client = new FakeProviderClient("thesportsdb", Result.Success(Fixtures));
        var gateway = CreateGateway(new LeagueExternalProviderDataReadModel("thesportsdb", "4328"), client);

        var result = await gateway.FetchLongTermFixturesAsync(LeagueId, "2025-2026");

        result.IsSuccess.Should().BeTrue();
        client.Calls.Should().Equal("long:4328:2025-2026");
    }

    [Fact]
    public async Task Fetch_ShouldPickTheClientRegisteredForTheLeagueProvider()
    {
        var otherClient = new FakeProviderClient("other-provider", Result.Success(Fixtures));
        var leagueClient = new FakeProviderClient("thesportsdb", Result.Success(Fixtures));
        var gateway = CreateGateway(
            new LeagueExternalProviderDataReadModel("thesportsdb", "4328"),
            otherClient,
            leagueClient);

        await gateway.FetchShortTermFixturesAsync(LeagueId);

        otherClient.Calls.Should().BeEmpty();
        leagueClient.Calls.Should().Equal("short:4328");
    }

    [Fact]
    public async Task Fetch_WhenTheStoredKeyIsDifferentlyCased_ShouldStillPickTheProviderClient()
    {
        var leagueClient = new FakeProviderClient("thesportsdb", Result.Success(Fixtures));
        var gateway = CreateGateway(new LeagueExternalProviderDataReadModel("TheSportsDB", "4328"), leagueClient);

        var result = await gateway.FetchShortTermFixturesAsync(LeagueId);

        result.IsSuccess.Should().BeTrue();
        leagueClient.Calls.Should().Equal("short:4328");
    }

    [Fact]
    public async Task Fetch_WhenLeagueDoesNotExist_ShouldFailWithoutCallingTheProvider()
    {
        var client = new FakeProviderClient("thesportsdb", Result.Success(Fixtures));
        var gateway = CreateGateway(null, client);

        var shortTerm = await gateway.FetchShortTermFixturesAsync(LeagueId);
        var longTerm = await gateway.FetchLongTermFixturesAsync(LeagueId, "2025-2026");

        shortTerm.Error.Should().Be(DomainErrors.League.NotFound(LeagueId));
        longTerm.Error.Should().Be(DomainErrors.League.NotFound(LeagueId));
        client.Calls.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("thesportsdb", null)]
    [InlineData(null, "4328")]
    public async Task Fetch_WhenLeagueIsNotLinkedToProvider_ShouldFailWithoutCallingTheProvider(
        string? providerName,
        string? providerLeagueId)
    {
        var client = new FakeProviderClient("thesportsdb", Result.Success(Fixtures));
        var gateway = CreateGateway(new LeagueExternalProviderDataReadModel(providerName, providerLeagueId), client);

        var result = await gateway.FetchShortTermFixturesAsync(LeagueId);

        result.Error.Should().Be(DomainErrors.League.NotLinkedToProvider);
        client.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task Fetch_WhenNoClientServesTheProvider_ShouldFail()
    {
        var gateway = CreateGateway(
            new LeagueExternalProviderDataReadModel("unknown-provider", "4328"),
            new FakeProviderClient("thesportsdb", Result.Success(Fixtures)));

        var result = await gateway.FetchShortTermFixturesAsync(LeagueId);

        result.Error.Should().Be(Errors.ExternalProvider.ProviderNotRegistered("unknown-provider"));
    }

    [Fact]
    public async Task Fetch_WhenProviderFails_ShouldReturnItsErrorUnchanged()
    {
        var client = new FakeProviderClient(
            "thesportsdb",
            Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(Errors.ExternalProvider.RateLimited));
        var gateway = CreateGateway(new LeagueExternalProviderDataReadModel("thesportsdb", "4328"), client);

        var result = await gateway.FetchLongTermFixturesAsync(LeagueId, "2025-2026");

        result.Error.Should().Be(Errors.ExternalProvider.RateLimited);
    }

    private static ExternalProviderGateway CreateGateway(
        LeagueExternalProviderDataReadModel? league,
        params IExternalProviderClient[] clients)
    {
        var leagueReadStore = Substitute.For<ILeagueReadStore>();
        leagueReadStore.GetLeagueExternalProviderDataAsync(LeagueId, Arg.Any<CancellationToken>())
            .Returns(league);

        return new ExternalProviderGateway(
            leagueReadStore,
            clients,
            NullLogger<ExternalProviderGateway>.Instance);
    }

    private sealed class FakeProviderClient(
        string providerName,
        Result<IReadOnlyList<ExternalProviderFixtureDto>> result) : IExternalProviderClient
    {
        public List<string> Calls { get; } = [];

        public ExternalProviderKey ProviderKey => TestProviders.Key(providerName);

        public Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchShortTermFixturesAsync(
            string providerLeagueId,
            CancellationToken cancellationToken = default)
        {
            Calls.Add($"short:{providerLeagueId}");
            return Task.FromResult(result);
        }

        public Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchLongTermFixturesAsync(
            string providerLeagueId,
            string seasonName,
            CancellationToken cancellationToken = default)
        {
            Calls.Add($"long:{providerLeagueId}:{seasonName}");
            return Task.FromResult(result);
        }
    }
}
