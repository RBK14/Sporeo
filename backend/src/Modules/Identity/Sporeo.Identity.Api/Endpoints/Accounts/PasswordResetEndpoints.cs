// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Identity.Api.RateLimiting;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Passwords.Commands.RequestPasswordReset;
using Sporeo.Identity.Core.Passwords.Commands.ResetPassword;

namespace Sporeo.Identity.Api.Endpoints.Accounts;

/// <summary>
/// Password reset: an e-mail with a link to the frontend, whose page then sets the new password here.
/// </summary>
public sealed class PasswordResetEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/auth")
            .WithTags("Accounts")
            .AllowAnonymous();

        group.MapPost("forgot-password", RequestPasswordResetAsync)
            .WithName("RequestPasswordReset")
            .WithSummary("Sends a password reset link.")
            .WithDescription(
                "E-mails a link that sets a new password to the account that uses the address. The answer is 202 " +
                "whether such an account exists or not, so it does not tell which addresses have one.")
            .RequireRateLimiting(IdentityRateLimiting.ForgotPasswordPolicy)
            .Produces(StatusCodes.Status202Accepted)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status429TooManyRequests)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);

        group.MapPost("reset-password", ResetPasswordAsync)
            .WithName("ResetPassword")
            .WithSummary("Sets a new password with a password reset link.")
            .WithDescription(
                "Sets the new password and signs the account out of every device; access tokens already issued stay " +
                "valid until they expire. A link that is invalid, expired or used already is answered with 400 " +
                "(Account.InvalidResetToken), a password that breaks the rules with 400 and the NewPassword field.")
            .RequireRateLimiting(IdentityRateLimiting.ResetPasswordPolicy)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status429TooManyRequests)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> RequestPasswordResetAsync(
        ForgotPasswordRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RequestPasswordResetCommand(request.Email), cancellationToken);

        return result.IsSuccess ? Results.Accepted() : result.Error.ToProblemResult();
    }

    private static async Task<IResult> ResetPasswordAsync(
        ResetPasswordRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ResetPasswordCommand(request.UserId, request.Token, request.NewPassword),
            cancellationToken);

        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblemResult();
    }
}
