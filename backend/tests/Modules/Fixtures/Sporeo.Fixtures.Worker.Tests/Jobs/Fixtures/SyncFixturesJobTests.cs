// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Quartz;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Leagues.ReadModels;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Worker.Jobs.Fixtures;
using MediatR;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Worker.Tests.Jobs.Fixtures;

public sealed class SyncFixturesJobTests
{
    private static readonly LeagueId LeagueId = LeagueId.FromValue(Guid.Parse("4f5b4c8e-0d7a-4c55-9d6e-3f1a2b3c4d5e"));

    private static readonly IReadOnlyList<ExternalProviderFixtureDto> Fixtures =
    [
        new(ExternalProviderKey.Create("thesportsdb").Value, "1", "Home vs Away", "2025-2026", DateTimeOffset.UtcNow, FixtureStatus.Scheduled, null)
    ];

    private readonly IExternalProviderGateway _gateway = Substitute.For<IExternalProviderGateway>();
    private readonly ISender _sender = Substitute.For<ISender>();

    [Fact]
    public async Task Dispatcher_ShouldTriggerShortTermJobWithInternalLeagueIdOnly()
    {
        var leagueReadStore = Substitute.For<ILeagueReadStore>();
        leagueReadStore.GetMonitoredLeaguesForSyncAsync(Arg.Any<CancellationToken>())
            .Returns([new MonitoredLeagueForSyncReadModel(LeagueId)]);

        var scheduler = Substitute.For<IScheduler>();
        var context = Substitute.For<IJobExecutionContext>();
        context.Scheduler.Returns(scheduler);

        var job = new SyncDispatcherJob(leagueReadStore, NullLogger<SyncDispatcherJob>.Instance);

        await job.Execute(context, CancellationToken.None);

        await scheduler.Received(1).TriggerJob(
            ShortTermSyncJob.Key,
            Arg.Is<JobDataMap>(data =>
                data.Count == 1 &&
                data.GetString(ShortTermSyncJob.LeagueIdKey) == LeagueId.Value.ToString()),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Execute_ShouldFetchThroughGatewayAndSaveTheFixtures()
    {
        var fixtures = Enumerable.Range(1, SyncFixturesBatchCommand.ChunkSize + 25)
            .Select(index => Fixtures[0] with { ProviderId = index.ToString() })
            .ToList();
        ShortTermFetchReturns(Result.Success<IReadOnlyList<ExternalProviderFixtureDto>>(fixtures));
        SaveReturns(Result.Success(SyncBatchResultDto.Create(fixtures.Count, 0, 0, 0)));

        await CreateShortTermJob().Execute(CreateContext(LeagueId.Value.ToString()), CancellationToken.None);

        await _gateway.Received(1).FetchShortTermFixturesAsync(LeagueId, Arg.Any<CancellationToken>());
        await _sender.Received(1).Send(
            Arg.Is<SyncFixturesBatchCommand>(command =>
                command.LeagueId == LeagueId && command.Fixtures.Count == fixtures.Count),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Execute_WhenProviderFails_ShouldThrowWithoutRefireAndNotSave()
    {
        ShortTermFetchReturns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(Errors.ExternalProvider.Unauthorized));

        var act = async () => await CreateShortTermJob().Execute(CreateContext(LeagueId.Value.ToString()), CancellationToken.None);

        (await act.Should().ThrowAsync<JobExecutionException>())
            .Which.RefireImmediately.Should().BeFalse();
        await _sender.DidNotReceive().Send(Arg.Any<SyncFixturesBatchCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Execute_WhenProviderFailureIsTransient_ShouldAskQuartzToRefire()
    {
        ShortTermFetchReturns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(Errors.ExternalProvider.Transient));

        var act = async () => await CreateShortTermJob().Execute(CreateContext(LeagueId.Value.ToString()), CancellationToken.None);

        (await act.Should().ThrowAsync<JobExecutionException>())
            .Which.RefireImmediately.Should().BeTrue();
    }

    [Fact]
    public async Task Execute_WhenProviderIsRateLimited_ShouldThrowWithoutRefire()
    {
        ShortTermFetchReturns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(Errors.ExternalProvider.RateLimited));

        var act = async () => await CreateShortTermJob().Execute(CreateContext(LeagueId.Value.ToString()), CancellationToken.None);

        (await act.Should().ThrowAsync<JobExecutionException>())
            .Which.RefireImmediately.Should().BeFalse();
        await _sender.DidNotReceive().Send(Arg.Any<SyncFixturesBatchCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Execute_WhenFetchReturnsEmptyList_ShouldCompleteWithoutSaving()
    {
        ShortTermFetchReturns(Result.Success<IReadOnlyList<ExternalProviderFixtureDto>>([]));

        await CreateShortTermJob().Execute(CreateContext(LeagueId.Value.ToString()), CancellationToken.None);

        await _sender.DidNotReceive().Send(Arg.Any<SyncFixturesBatchCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Execute_WhenSaveFails_ShouldThrowWithoutRefire()
    {
        ShortTermFetchReturns(Result.Success(Fixtures));
        SaveReturns(Result.Failure<SyncBatchResultDto>(Errors.Locking.ResourceBusy));

        var act = async () => await CreateShortTermJob().Execute(CreateContext(LeagueId.Value.ToString()), CancellationToken.None);

        (await act.Should().ThrowAsync<JobExecutionException>())
            .Which.RefireImmediately.Should().BeFalse();
    }

    [Fact]
    public async Task Execute_WhenBatchHasPartialSuccess_ShouldCompleteWithoutThrowing()
    {
        ShortTermFetchReturns(Result.Success(Fixtures));
        SaveReturns(Result.Success(SyncBatchResultDto.Create(1, 0, 0, failed: 1)));

        var act = async () => await CreateShortTermJob().Execute(CreateContext(LeagueId.Value.ToString()), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Execute_WhenTriggerHasNoValidLeagueId_ShouldSkipWithoutThrowing(string? rawLeagueId)
    {
        var act = async () => await CreateShortTermJob().Execute(CreateContext(rawLeagueId), CancellationToken.None);

        await act.Should().NotThrowAsync();
        await _gateway.DidNotReceiveWithAnyArgs().FetchShortTermFixturesAsync(default!, default);
    }

    [Fact]
    public async Task Execute_WhenTriggerWasPersistedWithProviderIdentity_ShouldSkipWithoutThrowing()
    {
        var context = Substitute.For<IJobExecutionContext>();
        context.MergedJobDataMap.Returns(new JobDataMap
        {
            ["ProviderName"] = "thesportsdb",
            ["ExternalLeagueId"] = "4328"
        });

        var act = async () => await CreateShortTermJob().Execute(context, CancellationToken.None);

        await act.Should().NotThrowAsync();
        await _gateway.DidNotReceiveWithAnyArgs().FetchShortTermFixturesAsync(default!, default);
    }

    [Fact]
    public async Task LongTermExecute_ShouldFetchTheCurrentSeasonOfEachLeagueAndSaveIt()
    {
        var otherLeagueId = LeagueId.New();
        _gateway.FetchLongTermFixturesAsync(Arg.Any<LeagueId>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(Fixtures));
        SaveReturns(Result.Success(SyncBatchResultDto.Create(1, 0, 0, 0)));

        await CreateLongTermJob(
                new LeagueWithCurrentSeasonReadModel(LeagueId, "2025-2026"),
                new LeagueWithCurrentSeasonReadModel(otherLeagueId, "2026"))
            .Execute(Substitute.For<IJobExecutionContext>(), CancellationToken.None);

        await _gateway.Received(1).FetchLongTermFixturesAsync(LeagueId, "2025-2026", Arg.Any<CancellationToken>());
        await _gateway.Received(1).FetchLongTermFixturesAsync(otherLeagueId, "2026", Arg.Any<CancellationToken>());
        await _sender.Received(1).Send(Arg.Is<SyncFixturesBatchCommand>(c => c.LeagueId == LeagueId), Arg.Any<CancellationToken>());
        await _sender.Received(1).Send(Arg.Is<SyncFixturesBatchCommand>(c => c.LeagueId == otherLeagueId), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LongTermExecute_WhenFetchReturnsEmptyList_ShouldSkipSaving()
    {
        _gateway.FetchLongTermFixturesAsync(Arg.Any<LeagueId>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyList<ExternalProviderFixtureDto>>([]));

        var act = async () => await CreateLongTermJob(new LeagueWithCurrentSeasonReadModel(LeagueId, "2025-2026"))
            .Execute(Substitute.For<IJobExecutionContext>(), CancellationToken.None);

        await act.Should().NotThrowAsync();
        await _sender.DidNotReceive().Send(Arg.Any<SyncFixturesBatchCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LongTermExecute_WhenBatchOnlyHasSkips_ShouldCompleteWithoutThrowing()
    {
        _gateway.FetchLongTermFixturesAsync(Arg.Any<LeagueId>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(Fixtures));
        SaveReturns(Result.Success(SyncBatchResultDto.Create(1, 0, skipped: 2, failed: 0)));

        var act = async () => await CreateLongTermJob(new LeagueWithCurrentSeasonReadModel(LeagueId, "2025-2026"))
            .Execute(Substitute.For<IJobExecutionContext>(), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task LongTermExecute_WhenBatchHasFailures_ShouldCompleteWithoutThrowing()
    {
        _gateway.FetchLongTermFixturesAsync(Arg.Any<LeagueId>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(Fixtures));
        SaveReturns(Result.Success(SyncBatchResultDto.Create(1, 0, skipped: 0, failed: 1)));

        var act = async () => await CreateLongTermJob(new LeagueWithCurrentSeasonReadModel(LeagueId, "2025-2026"))
            .Execute(Substitute.For<IJobExecutionContext>(), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task LongTermExecute_WhenOneLeagueFails_ShouldSyncTheRestAndThrowAtTheEnd()
    {
        var otherLeagueId = LeagueId.New();
        _gateway.FetchLongTermFixturesAsync(LeagueId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(Errors.ExternalProvider.Permanent));
        _gateway.FetchLongTermFixturesAsync(otherLeagueId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(Fixtures));
        SaveReturns(Result.Success(SyncBatchResultDto.Create(1, 0, 0, 0)));

        var act = async () => await CreateLongTermJob(
                new LeagueWithCurrentSeasonReadModel(LeagueId, "2025-2026"),
                new LeagueWithCurrentSeasonReadModel(otherLeagueId, "2025-2026"))
            .Execute(Substitute.For<IJobExecutionContext>(), CancellationToken.None);

        await act.Should().ThrowAsync<JobExecutionException>();
        await _sender.Received(1).Send(Arg.Is<SyncFixturesBatchCommand>(c => c.LeagueId == otherLeagueId), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LongTermExecute_WhenLeagueIsRateLimited_ShouldAbortRemainingLeaguesAndThrow()
    {
        var secondLeagueId = LeagueId.New();
        var thirdLeagueId = LeagueId.New();
        _gateway.FetchLongTermFixturesAsync(LeagueId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(Fixtures));
        _gateway.FetchLongTermFixturesAsync(secondLeagueId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(Errors.ExternalProvider.RateLimited));
        SaveReturns(Result.Success(SyncBatchResultDto.Create(1, 0, 0, 0)));

        var act = async () => await CreateLongTermJob(
                new LeagueWithCurrentSeasonReadModel(LeagueId, "2025-2026"),
                new LeagueWithCurrentSeasonReadModel(secondLeagueId, "2025-2026"),
                new LeagueWithCurrentSeasonReadModel(thirdLeagueId, "2025-2026"))
            .Execute(Substitute.For<IJobExecutionContext>(), CancellationToken.None);

        await act.Should().ThrowAsync<JobExecutionException>();
        await _gateway.DidNotReceive().FetchLongTermFixturesAsync(thirdLeagueId, Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _sender.Received(1).Send(Arg.Is<SyncFixturesBatchCommand>(c => c.LeagueId == LeagueId), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LongTermExecute_WhenLeagueIsUnavailable_ShouldContinueWithRemainingLeaguesAndThrow()
    {
        var secondLeagueId = LeagueId.New();
        var thirdLeagueId = LeagueId.New();
        _gateway.FetchLongTermFixturesAsync(LeagueId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(Fixtures));
        _gateway.FetchLongTermFixturesAsync(secondLeagueId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(Errors.ExternalProvider.Unavailable));
        _gateway.FetchLongTermFixturesAsync(thirdLeagueId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(Fixtures));
        SaveReturns(Result.Success(SyncBatchResultDto.Create(1, 0, 0, 0)));

        var act = async () => await CreateLongTermJob(
                new LeagueWithCurrentSeasonReadModel(LeagueId, "2025-2026"),
                new LeagueWithCurrentSeasonReadModel(secondLeagueId, "2025-2026"),
                new LeagueWithCurrentSeasonReadModel(thirdLeagueId, "2025-2026"))
            .Execute(Substitute.For<IJobExecutionContext>(), CancellationToken.None);

        await act.Should().ThrowAsync<JobExecutionException>();
        await _gateway.Received(1).FetchLongTermFixturesAsync(thirdLeagueId, Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _sender.Received(1).Send(Arg.Is<SyncFixturesBatchCommand>(c => c.LeagueId == thirdLeagueId), Arg.Any<CancellationToken>());
    }

    private void ShortTermFetchReturns(Result<IReadOnlyList<ExternalProviderFixtureDto>> result) =>
        _gateway.FetchShortTermFixturesAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>())
            .Returns(result);

    private void SaveReturns(Result<SyncBatchResultDto> result) =>
        _sender.Send(Arg.Any<SyncFixturesBatchCommand>(), Arg.Any<CancellationToken>())
            .Returns(result);

    private ShortTermSyncJob CreateShortTermJob() =>
        new(_gateway, _sender, NullLogger<ShortTermSyncJob>.Instance);

    private LongTermSyncJob CreateLongTermJob(params LeagueWithCurrentSeasonReadModel[] leagues)
    {
        var leagueReadStore = Substitute.For<ILeagueReadStore>();
        leagueReadStore.GetMonitoredLeaguesWithCurrentSeasonAsync(Arg.Any<CancellationToken>())
            .Returns(leagues);

        return new LongTermSyncJob(leagueReadStore, _gateway, _sender, NullLogger<LongTermSyncJob>.Instance);
    }

    private static IJobExecutionContext CreateContext(string? rawLeagueId)
    {
        var dataMap = new JobDataMap();
        if (rawLeagueId is not null)
            dataMap[ShortTermSyncJob.LeagueIdKey] = rawLeagueId;

        var context = Substitute.For<IJobExecutionContext>();
        context.MergedJobDataMap.Returns(dataMap);
        return context;
    }
}
