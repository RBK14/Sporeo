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
    // Names are sorted and searched case-insensitively and linguistically, the way the SQL Server collation did;
    // the default collation of a PostgreSQL database differs between hosts.
    private const string NameCollation = "und-x-icu";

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
            .UseCollation(NameCollation)
            .IsRequired();

        builder.Property(x => x.StartDate)
            .IsRequired();

        builder.HasIndex(x => x.StartDate)
            .HasDatabaseName("ix_fixtures_start_date");

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.ExternalProviderKey)
            .HasConversion(key => key!.Value, value => ExternalProviderKey.FromValue(value))
            .HasMaxLength(FieldLengths.ProviderKey);

        builder.Property(x => x.ExternalProviderId)
            .HasMaxLength(FieldLengths.ProviderId);

        builder.Ignore(x => x.ExternalProviderRef);

        builder.HasIndex(x => new { x.ExternalProviderKey, x.ExternalProviderId })
            .IsUnique()
            .HasFilter("external_provider_key IS NOT NULL AND external_provider_id IS NOT NULL AND NOT is_deleted")
            .HasDatabaseName("ix_fixtures_external_provider");

        // Lets synchronization find soft-deleted rows by provider id; the unique index above only covers active rows.
        builder.HasIndex(x => new { x.ExternalProviderKey, x.ExternalProviderId }, "ix_fixtures_external_provider_deleted")
            .HasFilter("external_provider_key IS NOT NULL AND external_provider_id IS NOT NULL AND is_deleted")
            .HasDatabaseName("ix_fixtures_external_provider_deleted");

        builder.Property(x => x.IsManuallyEdited)
            .IsRequired();

        builder.Property(x => x.CreatedOn).IsRequired();
        builder.Property(x => x.ModifiedOn);
        builder.Property(x => x.IsDeleted).IsRequired();
        builder.Property(x => x.DeletedOn);
    }
}
