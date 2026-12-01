// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MapsterMapper;
using MediatR;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Fixtures.Api.Extensions;
using Sporeo.Fixtures.Application.Common.ExternalProviders.GetExternalProviders;
using Sporeo.Fixtures.Contracts.Common;

namespace Sporeo.Fixtures.Api.Endpoints.Providers;

public sealed class ProviderAdminEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/admin/providers")
            .WithTags("Providers")
            .RequireAuthorization(AuthorizationPolicies.Admin);

        group.MapGet("", GetExternalProvidersAsync)
            .WithName("GetExternalProviders")
            .WithSummary("Gets the supported external data providers.")
            .WithDescription("Lists the providers records can be synchronized from, with the key used by provider filters " +
                "and the name shown to administrators.")
            .Produces<IReadOnlyList<ExternalProviderInfoResponse>>(StatusCodes.Status200OK)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> GetExternalProvidersAsync(
        ISender sender,
        IMapper mapper,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetExternalProvidersQuery(), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(mapper.Map<IReadOnlyList<ExternalProviderInfoResponse>>(result.Value))
            : result.Error.ToProblemResult();
    }
}
