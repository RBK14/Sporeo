// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Deletion;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Seasons.Commands.DeleteSeason;

internal sealed class DeleteSeasonCommandHandler(
    ISeasonRepository seasonRepository,
    AggregateDeletionCascade deletionCascade)
    : ICommandHandler<DeleteSeasonCommand>
{
    public async Task<Result> Handle(DeleteSeasonCommand request, CancellationToken cancellationToken)
    {
        // Deleted seasons are resolved too, so a repeated delete succeeds instead of returning not found.
        var season = await seasonRepository.GetByIdIncludingDeletedAsync(request.SeasonId, cancellationToken);
        if (season is null)
            return Result.Failure(Errors.Season.NotFound(request.SeasonId));

        return await deletionCascade.DeleteSeasonAsync(season, cancellationToken);
    }
}
