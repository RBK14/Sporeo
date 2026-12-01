// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Identity.Core.Sessions.Model;

namespace Sporeo.Identity.Core.Sessions.Commands.RefreshSignIn;

/// <summary>
/// Command that renews the tokens of a session from its refresh token.
/// </summary>
/// <param name="UserId">The account identifier from the refresh token.</param>
/// <param name="SecurityStamp">The security stamp from the refresh token.</param>
/// <param name="ClientId">The client that requests the tokens; decides which roles the tokens carry.</param>
public sealed record RefreshSignInCommand(Guid UserId, string SecurityStamp, string? ClientId)
    : ICommand<SignedInAccount>;
