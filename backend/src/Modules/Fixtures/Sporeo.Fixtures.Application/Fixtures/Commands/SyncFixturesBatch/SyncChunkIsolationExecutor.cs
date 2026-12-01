// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporeo.Fixtures.Application.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;

/// <summary>
/// Executes chunk sync commands in isolated DI scopes with unique-constraint retry and per-item fallback.
/// </summary>
internal sealed class SyncChunkIsolationExecutor(
    IServiceScopeFactory scopeFactory,
    IDatabaseExceptionClassifier exceptionClassifier,
    ILogger<SyncChunkIsolationExecutor> logger)
{
    private const int MaxUniqueViolationRetries = 3;

    public Task<SyncBatchResultDto> ProcessChunkWithIsolationAsync(
        SportId sportId,
        LeagueId leagueId,
        ExternalProviderKey providerKey,
        IReadOnlyDictionary<string, SeasonId> seasonMap,
        IReadOnlyList<ExternalProviderFixtureDto> chunk,
        CancellationToken cancellationToken) =>
        ProcessWithRetriesAsync(
            sportId,
            leagueId,
            providerKey,
            seasonMap,
            chunk,
            fallbackToPerItem: true,
            cancellationToken);

    private async Task<SyncBatchResultDto> ProcessWithRetriesAsync(
        SportId sportId,
        LeagueId leagueId,
        ExternalProviderKey providerKey,
        IReadOnlyDictionary<string, SeasonId> seasonMap,
        IReadOnlyList<ExternalProviderFixtureDto> chunk,
        bool fallbackToPerItem,
        CancellationToken cancellationToken)
    {
        Exception? lastUniqueViolation = null;

        for (var attempt = 1; attempt <= MaxUniqueViolationRetries; attempt++)
        {
            try
            {
                return await SendChunkAsync(sportId, leagueId, providerKey, seasonMap, chunk, cancellationToken);
            }
            catch (Exception ex) when (exceptionClassifier.IsUniqueConstraintViolation(ex))
            {
                lastUniqueViolation = ex;
                logger.LogWarning(
                    ex,
                    "Unique constraint conflict while syncing chunk of {Count} fixtures (attempt {Attempt}/{MaxAttempts}).",
                    chunk.Count,
                    attempt,
                    MaxUniqueViolationRetries);
            }
        }

        if (!fallbackToPerItem)
        {
            throw lastUniqueViolation ??
                  new InvalidOperationException("Unique constraint retries exhausted without capturing an exception.");
        }

        logger.LogWarning(
            lastUniqueViolation,
            "Chunk unique-constraint retries exhausted. Falling back to per-item isolation for {Count} fixtures.",
            chunk.Count);

        return await ProcessItemsIsolatedAsync(sportId, leagueId, providerKey, seasonMap, chunk, cancellationToken);
    }

    private async Task<SyncBatchResultDto> ProcessItemsIsolatedAsync(
        SportId sportId,
        LeagueId leagueId,
        ExternalProviderKey providerKey,
        IReadOnlyDictionary<string, SeasonId> seasonMap,
        IReadOnlyList<ExternalProviderFixtureDto> chunk,
        CancellationToken cancellationToken)
    {
        var aggregate = SyncBatchResultDto.Empty;

        foreach (var fixture in chunk)
        {
            try
            {
                var itemReport = await ProcessWithRetriesAsync(
                    sportId,
                    leagueId,
                    providerKey,
                    seasonMap,
                    [fixture],
                    fallbackToPerItem: false,
                    cancellationToken);

                aggregate = aggregate.Add(itemReport);
            }
            catch (Exception ex) when (exceptionClassifier.IsUniqueConstraintViolation(ex))
            {
                logger.LogWarning(
                    ex,
                    "Skipping fixture {ProviderKey}/{ProviderId} after unique constraint conflict.",
                    providerKey,
                    fixture.ProviderId);

                aggregate = aggregate.Add(SyncBatchResultDto.Create(0, 0, skipped: 1, failed: 0));
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Failed to sync fixture {ProviderKey}/{ProviderId} during per-item fallback.",
                    providerKey,
                    fixture.ProviderId);

                aggregate = aggregate.Add(SyncBatchResultDto.Create(0, 0, skipped: 0, failed: 1));
            }
        }

        return aggregate;
    }

    private async Task<SyncBatchResultDto> SendChunkAsync(
        SportId sportId,
        LeagueId leagueId,
        ExternalProviderKey providerKey,
        IReadOnlyDictionary<string, SeasonId> seasonMap,
        IReadOnlyList<ExternalProviderFixtureDto> chunk,
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var command = new SyncFixturesBatchChunkCommand(
            providerKey,
            sportId,
            leagueId,
            seasonMap,
            chunk);

        var result = await sender.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            logger.LogError(
                "Chunk sync returned a domain failure for {Count} fixtures: {ErrorCode} {ErrorMessage}",
                chunk.Count,
                result.Error.Code,
                result.Error.Message);

            return SyncBatchResultDto.Create(0, 0, skipped: 0, failed: chunk.Count);
        }

        return result.Value;
    }
}
