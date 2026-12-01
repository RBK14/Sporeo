// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MapsterMapper;
using MediatR;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;
using Sporeo.Fixtures.Contracts.Dashboard.Requests;
using Sporeo.Fixtures.Contracts.Dashboard.Responses;

namespace Sporeo.Fixtures.Api.Endpoints.Dashboard;

public sealed class DashboardAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/dashboard")
            .WithTags("Dashboard")
            .RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapGet("", GetAdminDashboardAsync)
            .WithName("GetAdminDashboard")
            .WithSummary("Gets the administration panel dashboard.")
            .WithDescription("Retrieves record counters (fixtures, upcoming fixtures, sports, leagues, seasons, monitored leagues, " +
                "venues needing geocoding review, manually locked and postponed or cancelled fixtures), the most recently changed " +
                "fixtures and fixture counts per sport. Soft-deleted records are not counted.")
            .Produces<AdminDashboardResponse>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> GetAdminDashboardAsync(
        [AsParameters] GetAdminDashboardRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var query = mapper.Map<GetAdminDashboardQuery>(request);

        var result = await sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(mapper.Map<AdminDashboardResponse>(result.Value))
            : result.Error.ToProblemResult();
    }
}
