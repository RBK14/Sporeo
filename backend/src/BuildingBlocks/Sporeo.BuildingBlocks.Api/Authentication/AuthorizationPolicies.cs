// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Api.Authentication;

/// <summary>
/// The authorization policies shared by the module APIs, registered by
/// <see cref="AuthenticationExtensions.AddBuildingBlocksAuthorization"/>.
/// </summary>
/// <example>
/// <code>
/// group.MapPost("/", CreateLeague).RequireAuthorization(AuthorizationPolicies.Admin);
/// </code>
/// </example>
public static class AuthorizationPolicies
{
    /// <summary>
    /// The policy of the administration endpoints: an authenticated user with the <see cref="AdminRole"/> role.
    /// </summary>
    public const string Admin = "Admin";

    /// <summary>
    /// The name of the administrator role in the access token. It must match <c>Roles.Admin</c> of the Identity
    /// service, which the building blocks do not reference.
    /// </summary>
    public const string AdminRole = "Admin";
}
