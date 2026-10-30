using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Configurations;

/// <summary>
/// EF Core mapping for <see cref="League"/>.
/// </summary>
internal class LeagueConfiguration : IEntityTypeConfiguration<League>
{
    // Names are sorted and searched case-insensitively and linguistically, the way the SQL Server collation did;
    // the default collation of a PostgreSQL database differs between hosts.
    private const string NameCollation = "und-x-icu";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<League> builder)
    {
        builder.ToTable("leagues");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasConversion(
                id => id.Value,
                value => LeagueId.FromValue(value))
            .ValueGeneratedNever();

        builder.Property(x => x.SportId)
            .HasConversion(
                id => id.Value,
                value => SportId.FromValue(value))
            .IsRequired();

        builder.HasOne<Sport>()
            .WithMany()
            .HasForeignKey(x => x.SportId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.Name)
            .HasMaxLength(FieldLengths.LeagueName)
            .UseCollation(NameCollation)
            .IsRequired();

        builder.Property(x => x.Country)
            .HasMaxLength(FieldLengths.Country);

        builder.Property(x => x.ExternalProviderKey)
            .HasConversion(key => key!.Value, value => ExternalProviderKey.FromValue(value))
            .HasMaxLength(FieldLengths.ProviderKey);

        builder.Property(x => x.ExternalProviderId)
            .HasMaxLength(FieldLengths.ProviderId);

        builder.Ignore(x => x.ExternalProviderRef);

        builder.HasIndex(x => new { x.ExternalProviderKey, x.ExternalProviderId })
            .IsUnique()
            .HasFilter("external_provider_key IS NOT NULL AND external_provider_id IS NOT NULL AND NOT is_deleted")
            .HasDatabaseName("ix_leagues_external_provider");

        builder.Property(x => x.IsMonitored)
            .IsRequired();

        // Conventional FK index retained explicitly so the filtered index below does not replace it.
        builder.HasIndex(x => x.SportId)
            .HasDatabaseName("ix_leagues_sport_id");

        builder.HasIndex(x => x.SportId, "ix_leagues_active_monitored_sport_id")
            .HasFilter("is_monitored AND NOT is_deleted")
            .HasDatabaseName("ix_leagues_active_monitored_sport_id");

        builder.Property(x => x.IsManuallyEdited)
            .IsRequired();

        builder.Property(x => x.CreatedOn).IsRequired();
        builder.Property(x => x.ModifiedOn);
        builder.Property(x => x.IsDeleted).IsRequired();
        builder.Property(x => x.DeletedOn);
    }
}
