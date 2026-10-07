using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Dashboard.Data;

namespace Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;

internal sealed class GetAdminDashboardQueryHandler(IDashboardAdminReadStore readStore)
    : IQueryHandler<GetAdminDashboardQuery, AdminDashboardReadModel>
{
    public async Task<Result<AdminDashboardReadModel>> Handle(
        GetAdminDashboardQuery request,
        CancellationToken cancellationToken)
    {
        var dashboard = await readStore.GetAdminDashboardAsync(request.RecentFixturesLimit, cancellationToken);
        return Result.Success(dashboard);
    }
}
