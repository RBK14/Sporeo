// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Fixtures.Common;

/// <summary>
/// Locks the aggregates of a fixture and only then loads it for modification, so an admin edit
/// cannot interleave with a fixture synchronization or a venue deletion.
/// </summary>
/// <remarks>
/// Synchronization locks fixtures through their league, so the league is locked first. The fixture is loaded
/// after the locks, because a tracked entity loaded earlier would keep the state from before a concurrent commit.
/// Callers must run as a transactional command.
/// </remarks>
internal sealed class FixtureLock(
    IFixtureRepository fixtureRepository,
    IAggregateLock aggregateLock)
{
    /// <summary>
    /// Locks the fixture's league and loads the fixture, including a soft-deleted one.
    /// </summary>
    /// <param name="fixtureId">The fixture to load.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The tracked fixture, or a failure when it does not exist or a lock cannot be acquired.</returns>
    public Task<Result<Fixture>> LockAndLoadAsync(FixtureId fixtureId, CancellationToken cancellationToken) =>
        LockAndLoadAsync(fixtureId, lockVenues: false, newVenueId: null, cancellationToken);

    /// <summary>
    /// Locks the fixture's league, its current venue and the venue it is about to be assigned, then loads the fixture.
    /// </summary>
    /// <param name="fixtureId">The fixture to load.</param>
    /// <param name="newVenueId">The venue the fixture is about to be assigned, if any.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The tracked fixture, or a failure when it does not exist or a lock cannot be acquired.</returns>
    public Task<Result<Fixture>> LockWithVenuesAndLoadAsync(
        FixtureId fixtureId,
        VenueId? newVenueId,
        CancellationToken cancellationToken) =>
        LockAndLoadAsync(fixtureId, lockVenues: true, newVenueId, cancellationToken);

    private async Task<Result<Fixture>> LockAndLoadAsync(
        FixtureId fixtureId,
        bool lockVenues,
        VenueId? newVenueId,
        CancellationToken cancellationToken)
    {
        var lockTargets = await fixtureRepository.GetLockTargetsAsync(fixtureId, cancellationToken);
        if (lockTargets is null)
            return Result.Failure<Fixture>(DomainErrors.Fixture.NotFound(fixtureId));

        if (lockTargets.LeagueId is not null)
        {
            var leagueLockResult = await aggregateLock.AcquireLeaguesAsync(
                [lockTargets.LeagueId],
                LockPurpose.AdminCommand,
                cancellationToken);
            if (leagueLockResult.IsFailure)
                return Result.Failure<Fixture>(leagueLockResult.Error);
        }

        if (lockVenues)
        {
            // The new venue must not be deleted meanwhile, and deleting the current one unassigns its upcoming
            // fixtures, which would undo this change. League before venues: the documented lock order.
            var venueIds = new[] { lockTargets.VenueId, newVenueId }.OfType<VenueId>();
            var venueLockResult = await aggregateLock.AcquireVenuesAsync(venueIds, LockPurpose.AdminCommand, cancellationToken);
            if (venueLockResult.IsFailure)
                return Result.Failure<Fixture>(venueLockResult.Error);
        }

        var fixture = await fixtureRepository.GetByIdIncludingDeletedAsync(fixtureId, cancellationToken);
        if (fixture is null)
            return Result.Failure<Fixture>(DomainErrors.Fixture.NotFound(fixtureId));

        // The entries were read before locking; when they changed meanwhile, the locks taken do not cover the fixture.
        var leagueChanged = fixture.LeagueId != lockTargets.LeagueId;
        var venueChanged = lockVenues && fixture.VenueId != lockTargets.VenueId;
        if (leagueChanged || venueChanged)
            return Result.Failure<Fixture>(Errors.Locking.ResourceBusy);

        return fixture;
    }
}
