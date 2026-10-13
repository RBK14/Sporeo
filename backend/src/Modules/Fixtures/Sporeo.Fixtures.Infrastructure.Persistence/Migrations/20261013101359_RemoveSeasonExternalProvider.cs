using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sporeo.Fixtures.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSeasonExternalProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_seasons_ExternalProvider",
                table: "seasons");

            migrationBuilder.DropColumn(
                name: "ExternalProviderId",
                table: "seasons");

            migrationBuilder.DropColumn(
                name: "ExternalProviderName",
                table: "seasons");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalProviderId",
                table: "seasons",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalProviderName",
                table: "seasons",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_seasons_ExternalProvider",
                table: "seasons",
                columns: new[] { "ExternalProviderName", "ExternalProviderId" },
                unique: true,
                filter: "[ExternalProviderName] IS NOT NULL AND [ExternalProviderId] IS NOT NULL AND [IsDeleted] = 0");
        }
    }
}
