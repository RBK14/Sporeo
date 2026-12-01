// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.UnlockFixtureForSync;

internal sealed class UnlockFixtureForSyncCommandHandler(FixtureLock fixtureLock)
    : ICommandHandler<UnlockFixtureForSyncCommand>
{
    public async Task<Result> Handle(UnlockFixtureForSyncCommand request, CancellationToken cancellationToken)
    {
        var fixtureResult = await fixtureLock.LockAndLoadAsync(request.FixtureId, cancellationToken);
        if (fixtureResult.IsFailure)
            return fixtureResult;

        return fixtureResult.Value.UnlockForSync();
    }
}
