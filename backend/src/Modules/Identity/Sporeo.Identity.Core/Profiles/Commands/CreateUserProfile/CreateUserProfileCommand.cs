// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Identity.Core.Profiles.Commands.CreateUserProfile;

/// <summary>
/// Command that creates the profile of a newly registered account.
/// Idempotent: when the account already has a profile, nothing changes and the command still succeeds.
/// </summary>
/// <param name="UserId">The registered account.</param>
/// <param name="DisplayName">The name chosen at registration; brought within the profile rules, never rejected.</param>
/// <param name="RegisteredAt">When the account was registered; becomes the creation time of the profile.</param>
public sealed record CreateUserProfileCommand(Guid UserId, string? DisplayName, DateTimeOffset RegisteredAt)
    : ICommand;
