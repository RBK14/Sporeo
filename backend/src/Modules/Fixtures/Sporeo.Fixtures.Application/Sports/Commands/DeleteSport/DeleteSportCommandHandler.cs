// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Deletion;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Sports.Commands.DeleteSport;

internal sealed class DeleteSportCommandHandler(
    ISportRepository sportRepository,
    AggregateDeletionCascade deletionCascade)
    : ICommandHandler<DeleteSportCommand>
{
    public async Task<Result> Handle(DeleteSportCommand request, CancellationToken cancellationToken)
    {
        // Deleted sports are resolved too, so a repeated delete succeeds instead of returning not found.
        var sport = await sportRepository.GetByIdIncludingDeletedAsync(request.SportId, cancellationToken);
        if (sport is null)
            return Result.Failure(Errors.Sport.NotFound(request.SportId));

        return await deletionCascade.DeleteSportAsync(sport, cancellationToken);
    }
}
