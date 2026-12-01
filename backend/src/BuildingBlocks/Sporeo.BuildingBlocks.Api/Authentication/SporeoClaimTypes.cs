// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Api.Authentication;

/// <summary>
/// The names of the claims carried by the access tokens of the Sporeo Identity service.
/// </summary>
/// <remarks>
/// JwtBearer keeps these names because <see cref="AuthenticationExtensions.AddBuildingBlocksJwtAuthentication"/>
/// turns off the inbound claim mapping; the OpenIddict validation keeps them as well.
/// </remarks>
public static class SporeoClaimTypes
{
    /// <summary>
    /// The identifier of the user account.
    /// </summary>
    public const string Subject = "sub";

    /// <summary>
    /// The email address of the user account.
    /// </summary>
    public const string Email = "email";

    /// <summary>
    /// A role of the user, one claim per role.
    /// </summary>
    public const string Role = "role";
}
