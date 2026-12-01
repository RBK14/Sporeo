// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// Settings of the tokens issued by <c>/connect/token</c>.
/// </summary>
public sealed class IdentityTokenOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Identity:Tokens";

    /// <summary>
    /// Gets the issuer written to the <c>iss</c> claim and served by discovery. Set explicitly, because the mobile app
    /// and the services in Aspire reach the Identity service under different addresses, and every token must carry
    /// the same issuer for the resource services to accept it.
    /// </summary>
    [Required]
    public Uri? Issuer { get; init; }

    /// <summary>
    /// Gets the resource written to the <c>aud</c> claim of access tokens and validated by every resource service.
    /// </summary>
    [Required]
    public string Audience { get; init; } = "sporeo-api";

    /// <summary>
    /// Gets how long an access token stays valid. Kept short, because a revoked session keeps its access token
    /// until it expires.
    /// </summary>
    public TimeSpan AccessTokenLifetime { get; init; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Gets how long a refresh token stays valid. Each refresh issues a new one with the full lifetime.
    /// </summary>
    public TimeSpan RefreshTokenLifetime { get; init; } = TimeSpan.FromDays(14);

    /// <summary>
    /// Gets the refresh token lifetime of tokens that carry the <c>Admin</c> role.
    /// </summary>
    public TimeSpan AdminRefreshTokenLifetime { get; init; } = TimeSpan.FromDays(1);

    /// <summary>
    /// Gets how long a refresh token already used can be used again without ending its session. Covers concurrent
    /// refreshes from several browser tabs and retries after a lost response; reuse after it revokes the session.
    /// </summary>
    public TimeSpan RefreshTokenReuseLeeway { get; init; } = TimeSpan.FromSeconds(30);
}
