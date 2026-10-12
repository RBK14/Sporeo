using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.ChangeFixtureStatus;

internal sealed class ChangeFixtureStatusCommandHandler(FixtureLock fixtureLock)
    : ICommandHandler<ChangeFixtureStatusCommand>
{
    public async Task<Result> Handle(ChangeFixtureStatusCommand request, CancellationToken cancellationToken)
    {
        var fixtureResult = await fixtureLock.LockAndLoadAsync(request.FixtureId, cancellationToken);
        if (fixtureResult.IsFailure)
            return fixtureResult;

        return fixtureResult.Value.ChangeStatusManually(request.Status);
    }
}
