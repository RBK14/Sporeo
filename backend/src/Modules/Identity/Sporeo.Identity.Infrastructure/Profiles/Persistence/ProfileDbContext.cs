using Microsoft.EntityFrameworkCore;
using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Infrastructure.Profiles.Persistence;

/// <summary>
/// EF Core database context for the user profiles. All its tables live in the <c>profile</c> schema.
/// </summary>
/// <remarks>
/// The profiles are meant to move to a future users service. They share the Identity database for now, but nothing
/// ties them to the accounts: no foreign key to <c>identity.AspNetUsers</c>, only the <c>UserId</c>, and a migrations
/// history of their own.
/// </remarks>
public sealed class ProfileDbContext(DbContextOptions<ProfileDbContext> options) : DbContext(options)
{
    /// <summary>
    /// The user profiles.
    /// </summary>
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(ProfileSchema.Name);
        modelBuilder.ApplyConfiguration(new UserProfileConfiguration());
    }
}
