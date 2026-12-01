// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Application.Abstractions.Identity;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Identity.Api.RateLimiting;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Accounts.Commands.DeleteAccount;

namespace Sporeo.Identity.Api.Endpoints.Accounts;

/// <summary>
/// Deletion of the signed-in user's own account: at once and for good, confirmed with the current password.
/// </summary>
public sealed class AccountDeletionEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // POST rather than DELETE /me: some proxies and HTTP clients drop the body of a DELETE request.
        app.MapPost("api/v1/me/deletion", DeleteAsync)
            .WithTags("Accounts")
            .RequireAuthorization()
            .RequireRateLimiting(IdentityRateLimiting.DeleteAccountPolicy)
            .WithName("DeleteAccount")
            .WithSummary("Deletes the account of the signed-in user.")
            .WithDescription(
                "Deletes the account and its data for good and signs it out of every device; access tokens already " +
                "issued stay valid until they expire. A wrong password is answered with 400 " +
                "(Account.IncorrectPassword) and counts towards the lockout, a locked-out account with 403 " +
                "(SignIn.LockedOut), the last administrator with 409 (Account.LastAdministrator).")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status403Forbidden)
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status429TooManyRequests)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> DeleteAsync(
        DeleteAccountRequest request,
        IUserContext userContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteAccountCommand(userContext.UserId, request.Password), cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblemResult();
    }
}
