// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Contracts.Profiles;

/// <summary>
/// The profile of the signed-in user.
/// </summary>
/// <param name="UserId">The identifier of the account, also the <c>sub</c> claim of its tokens.</param>
/// <param name="DisplayName">The name shown to other users.</param>
/// <param name="CreatedAt">When the account was registered.</param>
/// <param name="UpdatedAt">When the profile last changed; equal to <paramref name="CreatedAt"/> until the first change.</param>
public sealed record UserProfileResponse(
    Guid UserId,
    string DisplayName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
