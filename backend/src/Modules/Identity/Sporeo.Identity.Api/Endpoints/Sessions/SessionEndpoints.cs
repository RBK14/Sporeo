// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Application.Abstractions.Identity;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Identity.Core.Sessions.Commands.RevokeAllSessions;

namespace Sporeo.Identity.Api.Endpoints.Sessions;

/// <summary>
/// The sessions of the signed-in user. Signing out of one device goes through <c>/connect/revoke</c> instead.
/// </summary>
public sealed class SessionEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/me/sessions")
            .WithTags("Sessions")
            .RequireAuthorization();

        group.MapPost("revoke", RevokeAllAsync)
            .WithName("RevokeAllSessions")
            .WithSummary("Signs the user out of every device.")
            .WithDescription(
                "Revokes every refresh token of the user. Access tokens already issued stay valid until they expire.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> RevokeAllAsync(
        IUserContext userContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RevokeAllSessionsCommand(userContext.UserId), cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblemResult();
    }
}
