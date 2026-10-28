using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Catalogs.Commands.RequestCatalogRefresh;
using Sporeo.Fixtures.Application.Catalogs.Commands.UpdateMonitoring;
using Sporeo.Fixtures.Application.Catalogs.Queries.GetCatalog;
using Sporeo.Fixtures.Contracts.Catalogs.Requests;
using Sporeo.Fixtures.Contracts.Catalogs.Responses;
using Sporeo.Fixtures.Contracts.Common;

namespace Sporeo.Fixtures.Api.Endpoints.Catalogs;

public sealed class CatalogAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/catalogs")
            .WithTags("Catalogs")
            .RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapGet("", GetCatalogAsync)
            .WithName("GetCatalog")
            .WithSummary("Gets a paged catalog of sports and leagues.")
            .WithDescription("Retrieves a paginated list of sports and their associated leagues of the external provider, " +
                "from the catalog the worker caches on start and refreshes periodically. Never calls the provider: " +
                "until the catalog is cached it answers 503 with Catalog.Unavailable and Retry-After. " +
                "Used by administrators to browse available competitions.")
            .Produces<PagedResponse<CatalogSportResponse>>(StatusCodes.Status200OK)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("refresh", RefreshCatalogAsync)
            .WithName("RefreshCatalog")
            .WithSummary("Requests a refresh of the catalog of sports and leagues.")
            .WithDescription("Asks the worker to fetch the catalog from the external provider again and returns without " +
                "waiting for it. A request within a few minutes of the last refresh attempt, failed or not, " +
                "is ignored by the worker.")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapPut("monitoring", UpdateMonitoringAsync)
            .WithName("UpdateMonitoring")
            .WithSummary("Updates monitoring status for sports and leagues.")
            .WithDescription("Creates or updates sports and leagues from the external provider catalog, applying the specified monitoring status. " +
                "Raises domain events for newly enabled leagues, which start their synchronization.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status400BadRequest)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError)
            .ProducesApiProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> GetCatalogAsync(
        [AsParameters] GetCatalogRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var paginationParams = new PaginationParams(request.PageNumber, request.PageSize);
        var query = new GetCatalogQuery(paginationParams);

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        var response = mapper.Map<PagedResponse<CatalogSportResponse>>(result.Value);

        return Results.Ok(response);
    }

    private static async Task<IResult> RefreshCatalogAsync(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RequestCatalogRefreshCommand(), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.Accepted();
    }

    private static async Task<IResult> UpdateMonitoringAsync(
        [FromBody] UpdateMonitoringRequest request,
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var command = mapper.Map<UpdateMonitoringCommand>(request);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblemResult();
        }

        return Results.NoContent();
    }
}
