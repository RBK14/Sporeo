// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Sporeo.BuildingBlocks.Application.Abstractions.Identity;

namespace Sporeo.BuildingBlocks.Api.Authentication;

/// <summary>
/// Reads the current user from the <c>sub</c> claim of the authenticated request, whatever scheme authenticated it.
/// </summary>
internal sealed class HttpUserContext(IHttpContextAccessor httpContextAccessor) : IUserContext
{
    /// <inheritdoc />
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Thrown when the request is not authenticated or its principal has no valid user identifier: the caller
    /// reached code that requires a user without requiring authorization first.
    /// </exception>
    public Guid UserId
    {
        get
        {
            if (!IsAuthenticated)
            {
                throw new InvalidOperationException(
                    "The user identifier is only available for authenticated requests. " +
                    "Require authorization on the endpoint or check IsAuthenticated first.");
            }

            var subject = User!.FindFirstValue(SporeoClaimTypes.Subject);

            if (!Guid.TryParse(subject, out var userId) || userId == Guid.Empty)
            {
                throw new InvalidOperationException(
                    $"The authenticated user has no valid '{SporeoClaimTypes.Subject}' claim.");
            }

            return userId;
        }
    }

    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;
}
