using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Data;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Venues.Commands.UnlockVenueForSync;

internal sealed class UnlockVenueForSyncCommandHandler(
    IVenueRepository venueRepository,
    ICatalogLock catalogLock)
    : ICommandHandler<UnlockVenueForSyncCommand>
{
    public async Task<Result> Handle(UnlockVenueForSyncCommand request, CancellationToken cancellationToken)
    {
        var lockResult = await catalogLock.AcquireVenuesAsync([request.VenueId], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var venue = await venueRepository.GetByIdIncludingDeletedAsync(request.VenueId, cancellationToken);
        if (venue is null)
            return Result.Failure(DomainErrors.Venue.NotFound(request.VenueId));

        // A manually created venue is never matched by synchronization, so unlocking it would only hide that.
        if (string.IsNullOrWhiteSpace(venue.ExternalProviderId))
            return Result.Failure(Errors.Sync.NotLinkedToProvider);

        return venue.UnlockForSync();
    }
}
