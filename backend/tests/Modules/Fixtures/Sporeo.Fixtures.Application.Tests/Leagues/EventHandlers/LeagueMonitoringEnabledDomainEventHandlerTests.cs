// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Leagues.EventHandlers;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues.Events;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Leagues.EventHandlers;

public sealed class LeagueMonitoringEnabledDomainEventHandlerTests
{
    private static readonly IReadOnlyList<ExternalProviderFixtureDto> Fixtures =
    [
        new(TestProviders.Key("thesportsdb"), "1", "Home vs Away", "2025-2026", DateTimeOffset.UtcNow, FixtureStatus.Scheduled, null)
    ];

    private readonly IExternalProviderGateway _gateway = Substitute.For<IExternalProviderGateway>();
    private readonly ISender _sender = Substitute.For<ISender>();

    [Fact]
    public async Task Handle_ShouldFetchShortTermFixturesAndSaveThemForTheLeague()
    {
        var leagueId = LeagueId.New();
        GatewayReturns(Result.Success(Fixtures));
        SenderReturns(Result.Success(SyncBatchResultDto.Create(1, 0, 0, 0)));

        await CreateHandler().Handle(CreateNotification(leagueId), CancellationToken.None);

        await _gateway.Received(1).FetchShortTermFixturesAsync(leagueId, Arg.Any<CancellationToken>());
        await _sender.Received(1).Send(
            Arg.Is<SyncFixturesBatchCommand>(command => command.LeagueId == leagueId && command.Fixtures == Fixtures),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenProviderReturnsNoFixtures_ShouldNotSave()
    {
        GatewayReturns(Result.Success<IReadOnlyList<ExternalProviderFixtureDto>>([]));

        await CreateHandler().Handle(CreateNotification(LeagueId.New()), CancellationToken.None);

        await _sender.DidNotReceive().Send(Arg.Any<SyncFixturesBatchCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenBatchOnlyHasSkips_ShouldNotThrow()
    {
        GatewayReturns(Result.Success(Fixtures));
        SenderReturns(Result.Success(SyncBatchResultDto.Create(inserted: 1, updated: 0, skipped: 2, failed: 0)));

        var act = async () => await CreateHandler().Handle(CreateNotification(LeagueId.New()), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_WhenBatchHasFailures_ShouldNotThrow()
    {
        GatewayReturns(Result.Success(Fixtures));
        SenderReturns(Result.Success(SyncBatchResultDto.Create(inserted: 1, updated: 0, skipped: 0, failed: 1)));

        var act = async () => await CreateHandler().Handle(CreateNotification(LeagueId.New()), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_WhenProviderFails_ShouldThrowSoTheEventIsRedelivered()
    {
        GatewayReturns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(Errors.ExternalProvider.Permanent));

        var act = async () => await CreateHandler().Handle(CreateNotification(LeagueId.New()), CancellationToken.None);

        await act.Should().ThrowExactlyAsync<InvalidOperationException>()
            .WithMessage($"*{Errors.ExternalProvider.Permanent.Code}*");
        await _sender.DidNotReceive().Send(Arg.Any<SyncFixturesBatchCommand>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [MemberData(nameof(ProviderUnavailableErrors))]
    public async Task Handle_WhenProviderIsUnavailable_ShouldThrowSoTheEndpointPauses(Error error)
    {
        GatewayReturns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(error));

        var act = async () => await CreateHandler().Handle(CreateNotification(LeagueId.New()), CancellationToken.None);

        await act.Should().ThrowAsync<DependencyUnavailableException>()
            .WithMessage($"*{error.Code}*");
        await _sender.DidNotReceive().Send(Arg.Any<SyncFixturesBatchCommand>(), Arg.Any<CancellationToken>());
    }

    public static TheoryData<Error> ProviderUnavailableErrors =>
    [
        Errors.ExternalProvider.Unavailable,
        Errors.ExternalProvider.Transient,
        Errors.ExternalProvider.RateLimited
    ];

    [Fact]
    public async Task Handle_WhenSaveFails_ShouldThrowSoTheEventIsRedelivered()
    {
        GatewayReturns(Result.Success(Fixtures));
        SenderReturns(Result.Failure<SyncBatchResultDto>(DomainErrors.League.Deleted));

        var act = async () => await CreateHandler().Handle(CreateNotification(LeagueId.New()), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Handle_WhenLeagueWasDeleted_ShouldSkipWithoutThrowing()
    {
        var leagueId = LeagueId.New();
        GatewayReturns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(DomainErrors.League.NotFound(leagueId)));

        var act = async () => await CreateHandler().Handle(CreateNotification(leagueId), CancellationToken.None);

        await act.Should().NotThrowAsync();
        await _sender.DidNotReceive().Send(Arg.Any<SyncFixturesBatchCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenLeagueIsNotLinkedToProvider_ShouldSkipWithoutThrowing()
    {
        GatewayReturns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(DomainErrors.League.NotLinkedToProvider));

        var act = async () => await CreateHandler().Handle(CreateNotification(LeagueId.New()), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    private void GatewayReturns(Result<IReadOnlyList<ExternalProviderFixtureDto>> result) =>
        _gateway.FetchShortTermFixturesAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>())
            .Returns(result);

    private void SenderReturns(Result<SyncBatchResultDto> result) =>
        _sender.Send(Arg.Any<SyncFixturesBatchCommand>(), Arg.Any<CancellationToken>())
            .Returns(result);

    private LeagueMonitoringEnabledDomainEventHandler CreateHandler() =>
        new(_gateway, _sender, NullLogger<LeagueMonitoringEnabledDomainEventHandler>.Instance);

    private static DomainEventNotification<LeagueMonitoringEnabledDomainEvent> CreateNotification(LeagueId leagueId) =>
        new(new LeagueMonitoringEnabledDomainEvent(leagueId));
}
