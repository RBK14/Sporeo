using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetTopologySuite.Geometries;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Configurations;

/// <summary>
/// EF Core mapping for <see cref="Venue"/>, including owned address/coordinates and the indexed geography location.
/// </summary>
internal class VenueConfiguration : IEntityTypeConfiguration<Venue>
{
    // Names are sorted and searched case-insensitively and linguistically, the way the SQL Server collation did;
    // the default collation of a PostgreSQL database differs between hosts.
    private const string NameCollation = "und-x-icu";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Venue> builder)
    {
        builder.ToTable("venues");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasConversion(
                id => id.Value,
                value => VenueId.FromValue(value))
            .ValueGeneratedNever();

        builder.Property(x => x.Name)
           .HasMaxLength(FieldLengths.VenueName)
           .UseCollation(NameCollation)
           .IsRequired();

        builder.OwnsOne(x => x.Address, address =>
        {
            address.Property(a => a.Street)
                .HasColumnName("street")
                .HasMaxLength(FieldLengths.Street)
                .IsRequired(false);

            address.Property(a => a.City)
                .HasColumnName("city")
                .HasMaxLength(FieldLengths.City)
                .IsRequired(false);

            address.Property(a => a.Country)
                .HasColumnName("country")
                .HasMaxLength(FieldLengths.Country)
                .IsRequired();
        });
        builder.Navigation(x => x.Address).IsRequired(false);

        builder.OwnsOne(x => x.Coordinates, coordinates =>
        {
            coordinates.Property(c => c.Latitude)
                .HasColumnName("latitude")
                .HasColumnType("numeric(9,6)")
                .HasConversion(
                    value => (decimal)value,
                    value => (double)value)
                .IsRequired();

            coordinates.Property(c => c.Longitude)
                .HasColumnName("longitude")
                .HasColumnType("numeric(9,6)")
                .HasConversion(
                    value => (decimal)value,
                    value => (double)value)
                .IsRequired();
        });
        builder.Navigation(x => x.Coordinates).IsRequired(false);

        // PostGIS geography column maintained by VenueLocationInterceptor; the GiST index serves the nearby search.
        builder.Property<Point>("Location")
            .HasColumnType("geography (point, 4326)");

        builder.HasIndex(["Location"], "ix_venues_location")
            .HasDatabaseName("ix_venues_location")
            .HasMethod("gist");

        builder.Property(x => x.ExternalProviderKey)
            .HasConversion(key => key!.Value, value => ExternalProviderKey.FromValue(value))
            .HasMaxLength(FieldLengths.ProviderKey);

        builder.Property(x => x.ExternalProviderId)
            .HasMaxLength(FieldLengths.ProviderId);

        builder.Ignore(x => x.ExternalProviderRef);

        builder.HasIndex(x => new { x.ExternalProviderKey, x.ExternalProviderId })
            .IsUnique()
            .HasFilter("external_provider_key IS NOT NULL AND external_provider_id IS NOT NULL AND NOT is_deleted")
            .HasDatabaseName("ix_venues_external_provider");

        // Lets synchronization find soft-deleted rows by provider id; the unique index above only covers active rows.
        builder.HasIndex(x => new { x.ExternalProviderKey, x.ExternalProviderId }, "ix_venues_external_provider_deleted")
            .HasFilter("external_provider_key IS NOT NULL AND external_provider_id IS NOT NULL AND is_deleted")
            .HasDatabaseName("ix_venues_external_provider_deleted");

        builder.Property(x => x.IsManuallyEdited)
            .IsRequired();

        builder.Property(x => x.GeocodingStatus)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.GeocodingErrorCode)
            .HasMaxLength(100);

        builder.Property(x => x.LastGeocodingAttemptOn);

        builder.Property(x => x.CreatedOn).IsRequired();
        builder.Property(x => x.ModifiedOn);
        builder.Property(x => x.IsDeleted).IsRequired();
        builder.Property(x => x.DeletedOn);
    }
}
