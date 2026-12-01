// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Core.Profiles.Abstractions;

/// <summary>
/// Reads and writes user profiles.
/// </summary>
public interface IUserProfileRepository
{
    /// <summary>
    /// Finds the profile of an account.
    /// </summary>
    /// <param name="userId">The identifier of the account.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The profile, or <see langword="null"/> when the account has none yet.</returns>
    Task<UserProfile?> FindAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a profile unless the account already has one, so a redelivered registration event changes nothing.
    /// </summary>
    /// <param name="profile">The profile to create.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true"/> when the profile was created; <see langword="false"/> when it already existed.</returns>
    Task<bool> TryCreateAsync(UserProfile profile, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the display name of a profile.
    /// </summary>
    /// <param name="userId">The identifier of the account.</param>
    /// <param name="displayName">The new display name, already validated and trimmed.</param>
    /// <param name="updatedAt">When the change happens.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The changed profile, or <see langword="null"/> when the account has no profile yet.</returns>
    Task<UserProfile?> UpdateDisplayNameAsync(
        Guid userId,
        string displayName,
        DateTimeOffset updatedAt,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the profile of an account for good, so a redelivered deletion event changes nothing.
    /// </summary>
    /// <param name="userId">The identifier of the account.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true"/> when the profile was deleted; <see langword="false"/> when there was none.</returns>
    Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken = default);
}
