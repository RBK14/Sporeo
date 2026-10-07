using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Common;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.CancelFixture;

internal sealed class CancelFixtureCommandHandler(FixtureLock fixtureLock)
    : ICommandHandler<CancelFixtureCommand>
{
    public async Task<Result> Handle(CancelFixtureCommand request, CancellationToken cancellationToken)
    {
        var fixtureResult = await fixtureLock.LockAndLoadAsync(request.FixtureId, cancellationToken);
        if (fixtureResult.IsFailure)
            return fixtureResult;

        return fixtureResult.Value.CancelManually();
    }
}
