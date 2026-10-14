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
            .IsRequired();

        builder.Property(x => x.Country)
            .HasMaxLength(FieldLengths.Country);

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
            .HasDatabaseName("IX_leagues_ExternalProvider");

        builder.Property(x => x.IsMonitored)
            .IsRequired();

        // Conventional FK index retained explicitly so the filtered index below does not replace it.
        builder.HasIndex(x => x.SportId)
            .HasDatabaseName("IX_leagues_SportId");

        builder.HasIndex(x => x.SportId, "IX_leagues_ActiveMonitored_SportId")
            .HasFilter("[IsMonitored] = 1 AND [IsDeleted] = 0");

        builder.Property(x => x.IsManuallyEdited)
            .IsRequired();

        builder.Property(x => x.CreatedOn).IsRequired();
        builder.Property(x => x.ModifiedOn);
        builder.Property(x => x.IsDeleted).IsRequired();
        builder.Property(x => x.DeletedOn);
    }
}
