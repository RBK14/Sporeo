// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporeo.Identity.Core.Profiles;
using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Infrastructure.Profiles.Persistence;

internal sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("user_profiles");

        // The key is the account identifier from the registration event, so a redelivered event hits the same row.
        builder.HasKey(profile => profile.UserId);
        builder.Property(profile => profile.UserId).ValueGeneratedNever();

        builder.Property(profile => profile.DisplayName)
            .IsRequired()
            .HasMaxLength(UserProfileDisplayName.MaxLength);
    }
}
