using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common;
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

        var fixture = fixtureResult.Value;

        // A manually created fixture is never matched by synchronization, so unlocking it would only hide that.
        if (string.IsNullOrWhiteSpace(fixture.ExternalProviderId))
            return Result.Failure(Errors.Sync.NotLinkedToProvider);

        return fixture.UnlockForSync();
    }
}
