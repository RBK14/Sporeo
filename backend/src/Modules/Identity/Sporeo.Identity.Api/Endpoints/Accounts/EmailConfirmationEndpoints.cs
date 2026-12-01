// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Identity.Api.RateLimiting;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.EmailConfirmation.Commands.ConfirmEmail;
using Sporeo.Identity.Core.EmailConfirmation.Commands.ResendEmailConfirmation;

namespace Sporeo.Identity.Api.Endpoints.Accounts;

/// <summary>
/// E-mail address confirmation: after sign-up an e-mail with a link to the frontend, whose page then confirms the
/// address here.
/// </summary>
public sealed class EmailConfirmationEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/auth")
            .WithTags("Accounts")
            .AllowAnonymous();

        group.MapPost("confirm-email", ConfirmEmailAsync)
            .WithName("ConfirmEmail")
            .WithSummary("Confirms the e-mail address with an e-mail confirmation link.")
            .WithDescription(
                "Confirms the address of the account. A link followed again is answered with 204 as well. A link " +
                "that is invalid, expired or spent by a password reset or the end of all sessions is answered with " +
                "400 (Account.InvalidConfirmationToken); ask for a new one with resend-confirmation.")
            .RequireRateLimiting(IdentityRateLimiting.ConfirmEmailPolicy)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status429TooManyRequests)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapPost("resend-confirmation", ResendEmailConfirmationAsync)
            .WithName("ResendEmailConfirmation")
            .WithSummary("Sends a new e-mail confirmation link.")
            .WithDescription(
                "E-mails a new confirmation link to the account that uses the address, unless it is confirmed " +
                "already. The answer is 202 whether such an account exists or not, so it does not tell which " +
                "addresses have one.")
            .RequireRateLimiting(IdentityRateLimiting.ResendConfirmationPolicy)
            .Produces(StatusCodes.Status202Accepted)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status429TooManyRequests)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> ConfirmEmailAsync(
        ConfirmEmailRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ConfirmEmailCommand(request.UserId, request.Token), cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblemResult();
    }

    private static async Task<IResult> ResendEmailConfirmationAsync(
        ResendEmailConfirmationRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ResendEmailConfirmationCommand(request.Email), cancellationToken);

        return result.IsSuccess ? Results.Accepted() : result.Error.ToProblemResult();
    }
}
