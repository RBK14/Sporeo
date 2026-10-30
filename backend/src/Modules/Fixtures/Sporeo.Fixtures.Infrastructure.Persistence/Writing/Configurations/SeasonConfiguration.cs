using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Configurations;

/// <summary>
/// EF Core mapping for <see cref="Season"/>.
/// </summary>
internal class SeasonConfiguration : IEntityTypeConfiguration<Season>
{
    // Names are sorted and searched case-insensitively and linguistically, the way the SQL Server collation did;
    // the default collation of a PostgreSQL database differs between hosts.
    private const string NameCollation = "und-x-icu";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Season> builder)
    {
        builder.ToTable("seasons");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasConversion(
                id => id.Value,
                value => SeasonId.FromValue(value))
            .ValueGeneratedNever();

        builder.Property(x => x.LeagueId)
            .HasConversion(
                id => id.Value,
                value => LeagueId.FromValue(value))
            .IsRequired();

        builder.HasOne<League>()
            .WithMany()
            .HasForeignKey(x => x.LeagueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.Name)
            .HasMaxLength(FieldLengths.SeasonName)
            .UseCollation(NameCollation)
            .IsRequired();

        builder.Property(x => x.IsCurrent)
            .IsRequired();

        builder.HasIndex(x => x.LeagueId)
            .IsUnique()
            .HasFilter("is_current AND NOT is_deleted")
            .HasDatabaseName("ix_seasons_league_id_unique_current_season");

        // Named overload: an unnamed HasIndex(x => x.LeagueId) would resolve to the filtered index above.
        builder.HasIndex(x => x.LeagueId, "ix_seasons_league_id")
            .HasDatabaseName("ix_seasons_league_id");

        builder.Property(x => x.CreatedOn).IsRequired();
        builder.Property(x => x.ModifiedOn);
        builder.Property(x => x.IsDeleted).IsRequired();
        builder.Property(x => x.DeletedOn);
    }
}
