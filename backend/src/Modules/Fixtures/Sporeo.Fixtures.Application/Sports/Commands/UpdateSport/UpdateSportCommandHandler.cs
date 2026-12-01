// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Sports.Commands.UpdateSport;

internal sealed class UpdateSportCommandHandler(
    ISportRepository sportRepository,
    IAggregateLock aggregateLock)
    : ICommandHandler<UpdateSportCommand>
{
    public async Task<Result> Handle(UpdateSportCommand request, CancellationToken cancellationToken)
    {
        // Locked before loading, so a deletion committed meanwhile is reported instead of being overwritten.
        var lockResult = await aggregateLock.AcquireSportsAsync([request.SportId], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var sport = await sportRepository.GetByIdIncludingDeletedAsync(request.SportId, cancellationToken);
        if (sport is null)
            return Result.Failure(Errors.Sport.NotFound(request.SportId));

        return sport.Update(request.Name);
    }
}
