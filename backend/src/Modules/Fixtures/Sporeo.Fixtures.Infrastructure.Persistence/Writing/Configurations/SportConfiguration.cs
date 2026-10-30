using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Configurations;

/// <summary>
/// EF Core mapping for <see cref="Sport"/>.
/// </summary>
internal class SportConfiguration : IEntityTypeConfiguration<Sport>
{
    // Names are sorted and searched case-insensitively and linguistically, the way the SQL Server collation did;
    // the default collation of a PostgreSQL database differs between hosts.
    private const string NameCollation = "und-x-icu";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Sport> builder)
    {
        builder.ToTable("sports");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasConversion(
                id => id.Value,
                value => SportId.FromValue(value))
            .ValueGeneratedNever();

        builder.Property(x => x.Name)
            .HasMaxLength(FieldLengths.SportName)
            .UseCollation(NameCollation)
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
            .HasDatabaseName("ix_sports_external_provider");

        builder.Property(x => x.CreatedOn).IsRequired();
        builder.Property(x => x.ModifiedOn);
        builder.Property(x => x.IsDeleted).IsRequired();
        builder.Property(x => x.DeletedOn);
    }
}
