// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Identity.Core.Profiles.Commands.DeleteUserProfile;

/// <summary>
/// Command that deletes the profile of a deleted account for good.
/// Idempotent: when the account has no profile, nothing changes and the command still succeeds.
/// </summary>
/// <param name="UserId">The deleted account.</param>
public sealed record DeleteUserProfileCommand(Guid UserId) : ICommand;
