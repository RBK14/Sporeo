// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using Sporeo.BuildingBlocks.Api.Endpoints;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Api.Extensions;
using Sporeo.Identity.Api.RateLimiting;
using Sporeo.Identity.Api.Sessions;
using Sporeo.Identity.Core.Sessions.Commands.RefreshSignIn;
using Sporeo.Identity.Core.Sessions.Commands.SignInWithPassword;
using Sporeo.Identity.Core.Sessions.Model;
using Sporeo.Identity.Infrastructure.Configuration;
using Errors = Sporeo.Identity.Core.Common.Errors;
using OAuthErrors = OpenIddict.Abstractions.OpenIddictConstants.Errors;

namespace Sporeo.Identity.Api.Endpoints.Connect;

/// <summary>
/// The OAuth token endpoint. OpenIddict validates the request and the client first, then passes it through here
/// to decide who signs in; the response is written by OpenIddict again.
/// </summary>
public sealed class TokenEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // OAuth endpoints are described by discovery, not by OpenAPI, so Orval generates no client for them.
        app.MapPost("connect/token", ExchangeAsync)
            .ExcludeFromDescription()
            .RequireRateLimiting(IdentityRateLimiting.TokenPolicy);
    }

    private static async Task<IResult> ExchangeAsync(
        HttpContext httpContext,
        ISender sender,
        IOptions<IdentityTokenOptions> tokenOptions,
        CancellationToken cancellationToken)
    {
        var request = httpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("The OpenIddict server request cannot be retrieved.");

        // OpenIddict accepts no anonymous clients and rejects such a request first. The check stays because
        // the client decides which roles the tokens carry, so a request without one must never get tokens.
        if (string.IsNullOrEmpty(request.ClientId))
        {
            return OAuthErrorResults.Forbid(
                OAuthErrors.InvalidRequest,
                "The 'client_id' parameter is required.",
                ApiErrors.Request.Invalid.Code);
        }

        Result<SignedInAccount> result;
        IEnumerable<string> scopes;

        if (request.IsPasswordGrantType())
        {
            result = await sender.Send(
                new SignInWithPasswordCommand(request.Username ?? string.Empty, request.Password ?? string.Empty, request.ClientId),
                cancellationToken);
            scopes = request.GetScopes();
        }
        else if (request.IsRefreshTokenGrantType())
        {
            // OpenIddict has already validated the refresh token; this restores the principal stored in it.
            var authentication = await httpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            var principal = authentication.Principal
                ?? throw new InvalidOperationException("The refresh token principal cannot be retrieved.");

            if (!Guid.TryParse(principal.GetClaim(OpenIddictConstants.Claims.Subject), out var userId) ||
                principal.GetClaim(TokenPrincipalFactory.SecurityStampClaim) is not { Length: > 0 } securityStamp)
            {
                return Errors.SignIn.SessionExpired.ToOAuthError();
            }

            result = await sender.Send(new RefreshSignInCommand(userId, securityStamp, request.ClientId), cancellationToken);
            scopes = principal.GetScopes();
        }
        else
        {
            // Only the password and refresh token flows are enabled, so OpenIddict rejects any other grant first.
            throw new InvalidOperationException($"The grant type '{request.GrantType}' is not supported.");
        }

        if (result.IsFailure)
        {
            return result.Error.ToOAuthError();
        }

        return Results.SignIn(
            TokenPrincipalFactory.Create(result.Value, scopes, tokenOptions.Value),
            properties: null,
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}
