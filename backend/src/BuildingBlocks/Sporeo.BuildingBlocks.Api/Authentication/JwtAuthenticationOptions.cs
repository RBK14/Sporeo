// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.BuildingBlocks.Api.Authentication;

/// <summary>
/// Settings of the validation of the access tokens issued by the Sporeo Identity service, bound from the
/// <c>Authentication:Jwt</c> section.
/// </summary>
public sealed class JwtAuthenticationOptions
{
    /// <summary>
    /// The configuration section the options are bound from.
    /// </summary>
    public const string SectionName = "Authentication:Jwt";

    /// <summary>
    /// The <c>typ</c> header OpenIddict gives access tokens, the only token type the validation accepts.
    /// </summary>
    public const string AccessTokenType = "at+jwt";

    /// <summary>
    /// Gets the public address of the Identity service, the same as its issuer. The discovery document is read from
    /// it, and the accepted issuer comes from that document. The document lists its endpoints, the signing keys
    /// among them, under the issuer address, so the service must reach that address even when another one is set here.
    /// </summary>
    [Required]
    public Uri? Authority { get; init; }

    /// <summary>
    /// Gets the audience the access tokens must carry in their <c>aud</c> claim.
    /// </summary>
    [Required]
    public string Audience { get; init; } = "sporeo-api";

    /// <summary>
    /// Gets whether the discovery document must be read over HTTPS. Turned off only for local development.
    /// </summary>
    public bool RequireHttpsMetadata { get; init; } = true;

    /// <summary>
    /// Gets the clock difference tolerated when the lifetime of a token is checked. Kept well below the default of
    /// 5 minutes, which would be half the lifetime of an access token.
    /// </summary>
    public TimeSpan ClockSkew { get; init; } = TimeSpan.FromMinutes(1);
}
