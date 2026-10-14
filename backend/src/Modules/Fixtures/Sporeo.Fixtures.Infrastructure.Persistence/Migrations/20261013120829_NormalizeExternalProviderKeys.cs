using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sporeo.Fixtures.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeExternalProviderKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Provider identity used to store the display name; it now stores the stable provider key.
            foreach (var table in ProviderTables)
            {
                migrationBuilder.Sql(
                    $"UPDATE [{table}] SET [ExternalProviderName] = N'thesportsdb' WHERE [ExternalProviderName] = N'TheSportsDB';");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in ProviderTables)
            {
                migrationBuilder.Sql(
                    $"UPDATE [{table}] SET [ExternalProviderName] = N'TheSportsDB' WHERE [ExternalProviderName] = N'thesportsdb';");
            }
        }

        private static readonly string[] ProviderTables = ["sports", "leagues", "fixtures", "venues"];
    }
}
