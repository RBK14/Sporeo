using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Configurations;

/// <summary>
/// EF Core mapping for <see cref="Fixture"/>.
/// </summary>
internal class FixtureConfiguration : IEntityTypeConfiguration<Fixture>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Fixture> builder)
    {
        builder.ToTable("fixtures");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasConversion(
                id => id.Value,
                value => FixtureId.FromValue(value))
            .ValueGeneratedNever();

        builder.Property(x => x.VenueId)
            .HasConversion(
                id => id != null ? id.Value : (Guid?)null,
                value => value.HasValue ? VenueId.FromValue(value.Value) : null)
            .IsRequired(false);

        builder.HasOne<Venue>()
            .WithMany()
            .HasForeignKey(x => x.VenueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.SportId)
            .HasConversion(
                id => id.Value,
                value => SportId.FromValue(value))
            .IsRequired();

        builder.HasOne<Sport>()
            .WithMany()
            .HasForeignKey(x => x.SportId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.LeagueId)
            .HasConversion(
                id => id != null ? id.Value : (Guid?)null,
                value => value.HasValue ? LeagueId.FromValue(value.Value) : null)
            .IsRequired(false);

        builder.HasOne<League>()
            .WithMany()
            .HasForeignKey(x => x.LeagueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.SeasonId)
            .HasConversion(
                id => id != null ? id.Value : (Guid?)null,
                value => value.HasValue ? SeasonId.FromValue(value.Value) : null)
            .IsRequired(false);

        builder.HasOne<Season>()
            .WithMany()
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.Name)
            .HasMaxLength(FieldLengths.FixtureName)
            .IsRequired();

        builder.Property(x => x.StartDate)
            .IsRequired();

        builder.HasIndex(x => x.StartDate)
            .HasDatabaseName("IX_fixtures_StartDate");

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        // The column keeps its original name; it now stores the provider key (for example "thesportsdb").
        builder.Property(x => x.ExternalProviderKey)
            .HasColumnName("ExternalProviderName")
            .HasConversion(key => key!.Value, value => ExternalProviderKey.FromValue(value))
            .HasMaxLength(FieldLengths.ProviderName);

        builder.Property(x => x.ExternalProviderId)
            .HasMaxLength(FieldLengths.ProviderId);

        builder.Ignore(x => x.ExternalProviderRef);

        builder.HasIndex(x => new { x.ExternalProviderKey, x.ExternalProviderId })
            .IsUnique()
            .HasFilter("[ExternalProviderName] IS NOT NULL AND [ExternalProviderId] IS NOT NULL AND [IsDeleted] = 0")
            .HasDatabaseName("IX_fixtures_ExternalProvider");

        // Lets synchronization find soft-deleted rows by provider id; the unique index above only covers active rows.
        builder.HasIndex(x => new { x.ExternalProviderKey, x.ExternalProviderId }, "IX_fixtures_ExternalProvider_Deleted")
            .HasFilter("[ExternalProviderName] IS NOT NULL AND [ExternalProviderId] IS NOT NULL AND [IsDeleted] = 1");

        builder.Property(x => x.IsManuallyEdited)
            .IsRequired();

        builder.Property(x => x.CreatedOn).IsRequired();
        builder.Property(x => x.ModifiedOn);
        builder.Property(x => x.IsDeleted).IsRequired();
        builder.Property(x => x.DeletedOn);
    }
}
