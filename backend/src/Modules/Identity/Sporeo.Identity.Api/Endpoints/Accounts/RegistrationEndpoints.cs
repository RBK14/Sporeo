// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Identity.Api.RateLimiting;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Accounts.Commands.RegisterUser;

namespace Sporeo.Identity.Api.Endpoints.Accounts;

/// <summary>
/// Sign-up. It creates the account only; the client then signs in through <c>/connect/token</c>, the single sign-in flow.
/// </summary>
public sealed class RegistrationEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1/auth")
            .WithTags("Accounts")
            .AllowAnonymous();

        group.MapPost("register", RegisterAsync)
            .WithName("RegisterUser")
            .WithSummary("Creates an account.")
            .WithDescription(
                "Creates an account with the User role and returns its identifier without tokens; sign in through " +
                "the OAuth token endpoint afterwards. An address that already has an account is answered with 409. " +
                "Moments later an e-mail with a link that confirms the address goes out; while confirmed addresses " +
                "are required, signing in waits for that confirmation.")
            .RequireRateLimiting(IdentityRateLimiting.RegisterPolicy)
            .Produces<RegisteredUserResponse>(StatusCodes.Status201Created)
            .ProducesApiValidationProblem()
            .ProducesApiProblem(StatusCodes.Status409Conflict)
            .ProducesApiProblem(StatusCodes.Status429TooManyRequests)
            .ProducesApiProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> RegisterAsync(
        RegisterUserRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new RegisterUserCommand(request.Email, request.Password, request.DisplayName),
            cancellationToken);

        // No Location header: the account has no resource of its own in this API.
        return result.IsSuccess
            ? Results.Created((string?)null, new RegisteredUserResponse(result.Value))
            : result.Error.ToProblemResult();
    }
}
