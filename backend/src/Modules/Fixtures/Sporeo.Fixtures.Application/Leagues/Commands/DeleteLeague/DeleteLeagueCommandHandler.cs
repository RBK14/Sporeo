// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Deletion;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;

internal sealed class DeleteLeagueCommandHandler(
    ILeagueRepository leagueRepository,
    AggregateDeletionCascade deletionCascade)
    : ICommandHandler<DeleteLeagueCommand>
{
    public async Task<Result> Handle(DeleteLeagueCommand request, CancellationToken cancellationToken)
    {
        // Deleted leagues are resolved too, so a repeated delete succeeds instead of returning not found.
        var league = await leagueRepository.GetByIdIncludingDeletedAsync(request.LeagueId, cancellationToken);
        if (league is null)
            return Result.Failure(Errors.League.NotFound(request.LeagueId));

        return await deletionCascade.DeleteLeagueAsync(league, cancellationToken);
    }
}
