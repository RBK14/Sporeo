// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Core.Profiles.Commands.UpdateUserProfile;

/// <summary>
/// Command that changes the profile of an account.
/// </summary>
/// <param name="UserId">The account whose profile changes.</param>
/// <param name="DisplayName">The new name shown to other users.</param>
public sealed record UpdateUserProfileCommand(Guid UserId, string DisplayName) : ICommand<UserProfile>;
