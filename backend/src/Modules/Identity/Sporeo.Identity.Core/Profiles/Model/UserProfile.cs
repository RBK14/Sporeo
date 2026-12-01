// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Profiles.Model;

/// <summary>
/// The public face of a user, kept apart from the account: it knows the account only by <see cref="UserId"/>.
/// </summary>
public sealed class UserProfile
{
    /// <summary>
    /// The identifier of the account, also the <c>sub</c> claim of its tokens.
    /// </summary>
    public required Guid UserId { get; init; }

    /// <summary>
    /// The name shown to other users.
    /// </summary>
    public required string DisplayName { get; set; }

    /// <summary>
    /// When the account was registered.
    /// </summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// When the profile last changed; equal to <see cref="CreatedAt"/> until the first change.
    /// </summary>
    public required DateTimeOffset UpdatedAt { get; set; }
}
