// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MediatR;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Commands.EnsureSeasonsForSync;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Application.Abstractions;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Commands;

public sealed class SyncFixturesBatchCommandOrchestratorTests
{
    private static readonly Guid SportGuid = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task Handle_ShouldEnsureSeasonsThenSplitIntoChunksAndAggregateReports()
    {
        var fixtures = Enumerable.Range(1, SyncFixturesBatchCommand.ChunkSize + 25)
            .Select(index => new ExternalProviderFixtureDto(
                TestProviders.Key("thesportsdb"),
                index.ToString(),
                $"Match {index}",
                "2025-2026",
                DateTimeOffset.UtcNow,
                FixtureStatus.Scheduled,
                null))
            .ToList();

        var sender = Substitute.For<ISender>();
        var chunkCallCount = 0;

        sender.Send(Arg.Any<EnsureSeasonsForSyncCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyDictionary<string, SeasonId>>(
                new Dictionary<string, SeasonId> { ["2025-2026"] = SeasonId.FromValue(Guid.NewGuid()) }));

        sender.Send(Arg.Any<SyncFixturesBatchChunkCommand>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                chunkCallCount++;
                var command = ci.Arg<SyncFixturesBatchChunkCommand>();
                return Result.Success(SyncBatchResultDto.Create(command.Fixtures.Count, 0, 0, 0));
            });

        var handler = CreateHandler(sender);

        var result = await handler.Handle(
            new SyncFixturesBatchCommand(League.Id, fixtures),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        chunkCallCount.Should().Be(2);
        result.Value.Inserted.Should().Be(fixtures.Count);
        result.Value.Status.Should().Be(SyncBatchStatus.Succeeded);
        await sender.Received(1).Send(Arg.Any<EnsureSeasonsForSyncCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenUniqueViolation_ShouldRetryThenFallbackToPerItem()
    {
        var fixtures = new List<ExternalProviderFixtureDto>
        {
            new(TestProviders.Key("thesportsdb"), "1", "A", "2025-2026", DateTimeOffset.UtcNow, FixtureStatus.Scheduled, null),
            new(TestProviders.Key("thesportsdb"), "2", "B", "2025-2026", DateTimeOffset.UtcNow, FixtureStatus.Scheduled, null)
        };

        var sender = Substitute.For<ISender>();
        var chunkAttempts = 0;

        sender.Send(Arg.Any<EnsureSeasonsForSyncCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyDictionary<string, SeasonId>>(
                new Dictionary<string, SeasonId> { ["2025-2026"] = SeasonId.FromValue(Guid.NewGuid()) }));

        sender.Send(Arg.Any<SyncFixturesBatchChunkCommand>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var command = ci.Arg<SyncFixturesBatchChunkCommand>();
                if (command.Fixtures.Count > 1)
                {
                    chunkAttempts++;
                    throw CreateUniqueViolation();
                }

                return Result.Success(SyncBatchResultDto.Create(1, 0, 0, 0));
            });

        var classifier = Substitute.For<IDatabaseExceptionClassifier>();
        classifier.IsUniqueConstraintViolation(Arg.Any<Exception>()).Returns(true);

        var handler = CreateHandler(sender, classifier);

        var result = await handler.Handle(
            new SyncFixturesBatchCommand(League.Id, fixtures),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        chunkAttempts.Should().Be(3);
        result.Value.Inserted.Should().Be(2);
    }

    [Fact]
    public async Task Handle_WhenPerItemUniqueViolationExhausted_ShouldSkipItem()
    {
        var fixtures = new List<ExternalProviderFixtureDto>
        {
            new(TestProviders.Key("thesportsdb"), "1", "A", "2025-2026", DateTimeOffset.UtcNow, FixtureStatus.Scheduled, null)
        };

        var sender = Substitute.For<ISender>();
        sender.Send(Arg.Any<EnsureSeasonsForSyncCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyDictionary<string, SeasonId>>(
                new Dictionary<string, SeasonId> { ["2025-2026"] = SeasonId.FromValue(Guid.NewGuid()) }));

        sender.Send(Arg.Any<SyncFixturesBatchChunkCommand>(), Arg.Any<CancellationToken>())
            .Returns<Task<Result<SyncBatchResultDto>>>(_ => throw CreateUniqueViolation());

        var classifier = Substitute.For<IDatabaseExceptionClassifier>();
        classifier.IsUniqueConstraintViolation(Arg.Any<Exception>()).Returns(true);

        var handler = CreateHandler(sender, classifier);

        var result = await handler.Handle(
            new SyncFixturesBatchCommand(League.Id, fixtures),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Skipped.Should().Be(1);
        result.Value.Status.Should().Be(SyncBatchStatus.PartialSuccess);
    }

    [Fact]
    public async Task Handle_WhenInfrastructureFailure_ShouldMarkChunkAsFailedAndContinue()
    {
        var fixtures = new List<ExternalProviderFixtureDto>
        {
            new(TestProviders.Key("thesportsdb"), "1", "A", "2025-2026", DateTimeOffset.UtcNow, FixtureStatus.Scheduled, null)
        };

        var sender = Substitute.For<ISender>();
        sender.Send(Arg.Any<EnsureSeasonsForSyncCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyDictionary<string, SeasonId>>(
                new Dictionary<string, SeasonId> { ["2025-2026"] = SeasonId.FromValue(Guid.NewGuid()) }));

        sender.Send(Arg.Any<SyncFixturesBatchChunkCommand>(), Arg.Any<CancellationToken>())
            .Returns<Task<Result<SyncBatchResultDto>>>(_ => throw new InvalidOperationException("db down"));

        var handler = CreateHandler(sender);

        var result = await handler.Handle(
            new SyncFixturesBatchCommand(League.Id, fixtures),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Failed.Should().Be(1);
        result.Value.HasWarnings.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_ShouldPassTheLeagueProviderToChunks()
    {
        var sender = CreateSenderWithSeasons();
        sender.Send(Arg.Any<SyncFixturesBatchChunkCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(SyncBatchResultDto.Create(1, 0, 0, 0)));

        await CreateHandler(sender).Handle(
            new SyncFixturesBatchCommand(League.Id, [CreateFixture("1")]),
            CancellationToken.None);

        await sender.Received(1).Send(
            Arg.Is<SyncFixturesBatchChunkCommand>(command =>
                command.ProviderKey == TestProviders.Key() &&
                command.LeagueId == League.Id &&
                command.SportId == League.SportId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenLeagueMissing_ShouldFailWithoutEnsuringSeasons()
    {
        var sender = CreateSenderWithSeasons();
        var missingLeagueId = LeagueId.New();

        var result = await CreateHandler(sender).Handle(
            new SyncFixturesBatchCommand(missingLeagueId, [CreateFixture("1")]),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(DomainErrors.League.NotFound(missingLeagueId));
        await sender.DidNotReceive().Send(Arg.Any<EnsureSeasonsForSyncCommand>(), Arg.Any<CancellationToken>());
        await sender.DidNotReceive().Send(Arg.Any<SyncFixturesBatchChunkCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenLeagueIsNotLinkedToProvider_ShouldFailWithoutEnsuringSeasons()
    {
        var manualLeague = League.CreateManually(SportId.FromValue(SportGuid), "Local Cup", "Poland").Value;
        var sender = CreateSenderWithSeasons();

        var result = await CreateHandler(sender, league: manualLeague).Handle(
            new SyncFixturesBatchCommand(manualLeague.Id, [CreateFixture("1")]),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(DomainErrors.League.NotLinkedToProvider);
        await sender.DidNotReceive().Send(Arg.Any<EnsureSeasonsForSyncCommand>(), Arg.Any<CancellationToken>());
    }

    private static readonly League League = League.CreateFromProvider(
        SportId.FromValue(SportGuid),
        "Premier League",
        "England",
        TestProviders.Ref("ext-league-1", "thesportsdb")).Value;

    private static ExternalProviderFixtureDto CreateFixture(string providerId) =>
        new(TestProviders.Key("thesportsdb"), providerId, $"Match {providerId}", "2025-2026", DateTimeOffset.UtcNow, FixtureStatus.Scheduled, null);

    private static ISender CreateSenderWithSeasons()
    {
        var sender = Substitute.For<ISender>();
        sender.Send(Arg.Any<EnsureSeasonsForSyncCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyDictionary<string, SeasonId>>(
                new Dictionary<string, SeasonId> { ["2025-2026"] = SeasonId.FromValue(Guid.NewGuid()) }));
        return sender;
    }

    private static SyncFixturesBatchCommandHandler CreateHandler(
        ISender sender,
        IDatabaseExceptionClassifier? classifier = null,
        League? league = null)
    {
        league ??= League;
        var leagueRepository = Substitute.For<ILeagueRepository>();
        leagueRepository
            .GetByIdAsync(league.Id, Arg.Any<CancellationToken>())
            .Returns(league);

        if (classifier is null)
        {
            classifier = Substitute.For<IDatabaseExceptionClassifier>();
            classifier.IsUniqueConstraintViolation(Arg.Any<Exception>()).Returns(false);
        }

        return new SyncFixturesBatchCommandHandler(
            leagueRepository,
            new SyncChunkIsolationExecutor(
                CreateScopeFactory(sender),
                classifier,
                NullLogger<SyncChunkIsolationExecutor>.Instance),
            CreateScopeFactory(sender),
            NullLogger<SyncFixturesBatchCommandHandler>.Instance);
    }

    private static IServiceScopeFactory CreateScopeFactory(ISender sender)
    {
        var scope = Substitute.For<IServiceScope>();
        var provider = Substitute.For<IServiceProvider>();
        provider.GetService(typeof(ISender)).Returns(sender);
        scope.ServiceProvider.Returns(provider);

        var scopeFactory = Substitute.For<IServiceScopeFactory>();
        scopeFactory.CreateScope().Returns(scope);
        return scopeFactory;
    }

    private static Exception CreateUniqueViolation() =>
        new InvalidOperationException("unique");
}
