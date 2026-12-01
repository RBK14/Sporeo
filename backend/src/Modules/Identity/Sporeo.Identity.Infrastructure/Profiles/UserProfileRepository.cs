// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Model;
using Sporeo.Identity.Infrastructure.Profiles.Persistence;

namespace Sporeo.Identity.Infrastructure.Profiles;

/// <summary>
/// <see cref="IUserProfileRepository"/> backed by <see cref="ProfileDbContext"/>.
/// </summary>
internal sealed class UserProfileRepository(ProfileDbContext dbContext) : IUserProfileRepository
{
    /// <inheritdoc />
    public Task<UserProfile?> FindAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.UserProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(profile => profile.UserId == userId, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> TryCreateAsync(UserProfile profile, CancellationToken cancellationToken = default)
    {
        // A redelivered event usually finds the profile here; the key below settles the rare concurrent delivery.
        if (await dbContext.UserProfiles.AnyAsync(existing => existing.UserId == profile.UserId, cancellationToken))
        {
            return false;
        }

        dbContext.UserProfiles.Add(profile);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (PostgresErrors.IsUniqueKeyViolation(exception))
        {
            // Another delivery of the same event created the profile in the meantime: the same outcome.
            dbContext.Entry(profile).State = EntityState.Detached;
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<UserProfile?> UpdateDisplayNameAsync(
        Guid userId,
        string displayName,
        DateTimeOffset updatedAt,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.UserProfiles
            .SingleOrDefaultAsync(existing => existing.UserId == userId, cancellationToken);
        if (profile is null)
        {
            return null;
        }

        profile.DisplayName = displayName;
        profile.UpdatedAt = updatedAt;
        await dbContext.SaveChangesAsync(cancellationToken);

        return profile;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.UserProfiles
            .Where(profile => profile.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken) > 0;
}
