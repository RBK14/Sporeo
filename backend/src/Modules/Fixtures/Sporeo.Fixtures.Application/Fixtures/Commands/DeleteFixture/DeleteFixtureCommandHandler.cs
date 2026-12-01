// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.DeleteFixture;

internal sealed class DeleteFixtureCommandHandler(IFixtureRepository fixtureRepository)
    : ICommandHandler<DeleteFixtureCommand>
{
    public async Task<Result> Handle(DeleteFixtureCommand request, CancellationToken cancellationToken)
    {
        // Deleted fixtures are resolved too, so a repeated delete succeeds instead of returning not found.
        var fixture = await fixtureRepository.GetByIdIncludingDeletedAsync(request.FixtureId, cancellationToken);
        if (fixture is null)
            return Result.Failure(Errors.Fixture.NotFound(request.FixtureId));

        fixture.Delete();

        return Result.Success();
    }
}
