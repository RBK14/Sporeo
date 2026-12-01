// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;
using Sporeo.Identity.Core.Sessions.Abstractions;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Infrastructure.Sessions;

/// <summary>
/// <see cref="ISessionRevoker"/> backed by the OpenIddict token store and ASP.NET Core Identity.
/// </summary>
/// <remarks>
/// The tokens and authorizations are revoked first and the security stamp changes last. A refresh that runs between
/// the two steps issues a refresh token with the old stamp, which the next refresh rejects; so the stamp guarantees
/// the sign-out, and the revocation also ends sessions whose refresh token is never used again.
/// </remarks>
internal sealed partial class SessionRevoker(
    IOpenIddictTokenManager tokenManager,
    IOpenIddictAuthorizationManager authorizationManager,
    UserManager<User> userManager,
    IdentityDbContext dbContext,
    ILogger<SessionRevoker> logger) : ISessionRevoker
{
    /// <inheritdoc />
    public async Task RevokeAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var subject = userId.ToString();

        // Bulk updates: every token and authorization of the subject, whichever client received it.
        var tokens = await tokenManager.RevokeBySubjectAsync(subject, cancellationToken);
        var authorizations = await authorizationManager.RevokeBySubjectAsync(subject, cancellationToken);

        var user = await userManager.FindByIdAsync(subject);
        if (user is not null)
        {
            await IdentityConcurrency.WriteAsync(
                dbContext,
                user,
                () => userManager.UpdateSecurityStampAsync(user),
                "Changing the security stamp");
        }

        LogSessionsRevoked(userId, tokens, authorizations);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Revoked all sessions of user {UserId}: {TokenCount} tokens, {AuthorizationCount} authorizations.")]
    private partial void LogSessionsRevoked(Guid userId, long tokenCount, long authorizationCount);
}
