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
           .IsRequired();

        builder.OwnsOne(x => x.Address, address =>
        {
            address.Property(a => a.Street)
                .HasColumnName("Street")
                .HasMaxLength(FieldLengths.Street)
                .IsRequired(false);

            address.Property(a => a.City)
                .HasColumnName("City")
                .HasMaxLength(FieldLengths.City)
                .IsRequired(false);

            address.Property(a => a.Country)
                .HasColumnName("Country")
                .HasMaxLength(FieldLengths.Country)
                .IsRequired();
        });
        builder.Navigation(x => x.Address).IsRequired(false);

        builder.OwnsOne(x => x.Coordinates, coordinates =>
        {
            coordinates.Property(c => c.Latitude)
                .HasColumnName("Latitude")
                .HasColumnType("decimal(9,6)")
                .HasConversion(
                    value => (decimal)value,
                    value => (double)value)
                .IsRequired();

            coordinates.Property(c => c.Longitude)
                .HasColumnName("Longitude")
                .HasColumnType("decimal(9,6)")
                .HasConversion(
                    value => (decimal)value,
                    value => (double)value)
                .IsRequired();
        });
        builder.Navigation(x => x.Coordinates).IsRequired(false);

        // Regular geography column maintained by VenueLocationInterceptor.
        // Spatial index is created manually in the InitialCreate migration.
        builder.Property<Point>("Location")
            .HasColumnType("geography");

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
            .HasDatabaseName("IX_venues_ExternalProvider");

        // Lets synchronization find soft-deleted rows by provider id; the unique index above only covers active rows.
        builder.HasIndex(x => new { x.ExternalProviderKey, x.ExternalProviderId }, "IX_venues_ExternalProvider_Deleted")
            .HasFilter("[ExternalProviderName] IS NOT NULL AND [ExternalProviderId] IS NOT NULL AND [IsDeleted] = 1");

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
