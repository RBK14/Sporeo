using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sporeo.Fixtures.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeletedExternalProviderIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_venues_ExternalProvider_Deleted",
                table: "venues",
                columns: new[] { "ExternalProviderName", "ExternalProviderId" },
                filter: "[ExternalProviderName] IS NOT NULL AND [ExternalProviderId] IS NOT NULL AND [IsDeleted] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_fixtures_ExternalProvider_Deleted",
                table: "fixtures",
                columns: new[] { "ExternalProviderName", "ExternalProviderId" },
                filter: "[ExternalProviderName] IS NOT NULL AND [ExternalProviderId] IS NOT NULL AND [IsDeleted] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_venues_ExternalProvider_Deleted",
                table: "venues");

            migrationBuilder.DropIndex(
                name: "IX_fixtures_ExternalProvider_Deleted",
                table: "fixtures");
        }
    }
}
