using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;

internal sealed class GetAdminLeagueDetailsQueryHandler(ILeagueAdminReadStore readStore)
    : IQueryHandler<GetAdminLeagueDetailsQuery, AdminLeagueDetailsReadModel>
{
    public async Task<Result<AdminLeagueDetailsReadModel>> Handle(
        GetAdminLeagueDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var details = await readStore.GetAdminLeagueDetailsAsync(request.LeagueId, cancellationToken);
        return details is null
            ? Result.Failure<AdminLeagueDetailsReadModel>(Errors.League.NotFound(request.LeagueId))
            : Result.Success(details);
    }
}
