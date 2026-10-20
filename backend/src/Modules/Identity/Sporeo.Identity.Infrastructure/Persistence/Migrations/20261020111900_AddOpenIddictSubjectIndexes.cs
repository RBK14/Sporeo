using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sporeo.Identity.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOpenIddictSubjectIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_OpenIddictTokens_Subject",
                schema: "identity",
                table: "OpenIddictTokens",
                column: "Subject");

            migrationBuilder.CreateIndex(
                name: "IX_OpenIddictAuthorizations_Subject",
                schema: "identity",
                table: "OpenIddictAuthorizations",
                column: "Subject");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OpenIddictTokens_Subject",
                schema: "identity",
                table: "OpenIddictTokens");

            migrationBuilder.DropIndex(
                name: "IX_OpenIddictAuthorizations_Subject",
                schema: "identity",
                table: "OpenIddictAuthorizations");
        }
    }
}
