using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sporeo.Fixtures.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameTablesToPascalCase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_fixtures_leagues_LeagueId",
                table: "fixtures");

            migrationBuilder.DropForeignKey(
                name: "FK_fixtures_seasons_SeasonId",
                table: "fixtures");

            migrationBuilder.DropForeignKey(
                name: "FK_fixtures_sports_SportId",
                table: "fixtures");

            migrationBuilder.DropForeignKey(
                name: "FK_fixtures_venues_VenueId",
                table: "fixtures");

            migrationBuilder.DropForeignKey(
                name: "FK_leagues_sports_SportId",
                table: "leagues");

            migrationBuilder.DropForeignKey(
                name: "FK_seasons_leagues_LeagueId",
                table: "seasons");

            migrationBuilder.RenameTable(
                name: "venues",
                newName: "Venues");

            migrationBuilder.RenameTable(
                name: "sports",
                newName: "Sports");

            migrationBuilder.RenameTable(
                name: "seasons",
                newName: "Seasons");

            migrationBuilder.RenameTable(
                name: "leagues",
                newName: "Leagues");

            migrationBuilder.RenameTable(
                name: "fixtures",
                newName: "Fixtures");

            migrationBuilder.RenameTable(
                name: "outbox-messages",
                newName: "OutboxMessages");

            migrationBuilder.RenameIndex(
                name: "IX_venues_ExternalProvider_Deleted",
                table: "Venues",
                newName: "IX_Venues_ExternalProvider_Deleted");

            migrationBuilder.RenameIndex(
                name: "IX_venues_ExternalProvider",
                table: "Venues",
                newName: "IX_Venues_ExternalProvider");

            migrationBuilder.RenameIndex(
                name: "IX_sports_ExternalProvider",
                table: "Sports",
                newName: "IX_Sports_ExternalProvider");

            migrationBuilder.RenameIndex(
                name: "IX_seasons_LeagueId_UniqueCurrentSeason",
                table: "Seasons",
                newName: "IX_Seasons_LeagueId_UniqueCurrentSeason");

            migrationBuilder.RenameIndex(
                name: "IX_seasons_LeagueId",
                table: "Seasons",
                newName: "IX_Seasons_LeagueId");

            migrationBuilder.RenameIndex(
                name: "IX_leagues_SportId",
                table: "Leagues",
                newName: "IX_Leagues_SportId");

            migrationBuilder.RenameIndex(
                name: "IX_leagues_ExternalProvider",
                table: "Leagues",
                newName: "IX_Leagues_ExternalProvider");

            migrationBuilder.RenameIndex(
                name: "IX_leagues_ActiveMonitored_SportId",
                table: "Leagues",
                newName: "IX_Leagues_ActiveMonitored_SportId");

            migrationBuilder.RenameIndex(
                name: "IX_fixtures_VenueId",
                table: "Fixtures",
                newName: "IX_Fixtures_VenueId");

            migrationBuilder.RenameIndex(
                name: "IX_fixtures_StartDate",
                table: "Fixtures",
                newName: "IX_Fixtures_StartDate");

            migrationBuilder.RenameIndex(
                name: "IX_fixtures_SportId",
                table: "Fixtures",
                newName: "IX_Fixtures_SportId");

            migrationBuilder.RenameIndex(
                name: "IX_fixtures_SeasonId",
                table: "Fixtures",
                newName: "IX_Fixtures_SeasonId");

            migrationBuilder.RenameIndex(
                name: "IX_fixtures_LeagueId",
                table: "Fixtures",
                newName: "IX_Fixtures_LeagueId");

            migrationBuilder.RenameIndex(
                name: "IX_fixtures_ExternalProvider_Deleted",
                table: "Fixtures",
                newName: "IX_Fixtures_ExternalProvider_Deleted");

            migrationBuilder.RenameIndex(
                name: "IX_fixtures_ExternalProvider",
                table: "Fixtures",
                newName: "IX_Fixtures_ExternalProvider");

            migrationBuilder.RenameIndex(
                name: "PK_venues",
                table: "Venues",
                newName: "PK_Venues");

            migrationBuilder.RenameIndex(
                name: "PK_sports",
                table: "Sports",
                newName: "PK_Sports");

            migrationBuilder.RenameIndex(
                name: "PK_seasons",
                table: "Seasons",
                newName: "PK_Seasons");

            migrationBuilder.RenameIndex(
                name: "PK_leagues",
                table: "Leagues",
                newName: "PK_Leagues");

            migrationBuilder.RenameIndex(
                name: "PK_fixtures",
                table: "Fixtures",
                newName: "PK_Fixtures");

            migrationBuilder.RenameIndex(
                name: "PK_outbox-messages",
                table: "OutboxMessages",
                newName: "PK_OutboxMessages");

            migrationBuilder.AddForeignKey(
                name: "FK_Fixtures_Leagues_LeagueId",
                table: "Fixtures",
                column: "LeagueId",
                principalTable: "Leagues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Fixtures_Seasons_SeasonId",
                table: "Fixtures",
                column: "SeasonId",
                principalTable: "Seasons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Fixtures_Sports_SportId",
                table: "Fixtures",
                column: "SportId",
                principalTable: "Sports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Fixtures_Venues_VenueId",
                table: "Fixtures",
                column: "VenueId",
                principalTable: "Venues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Leagues_Sports_SportId",
                table: "Leagues",
                column: "SportId",
                principalTable: "Sports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Seasons_Leagues_LeagueId",
                table: "Seasons",
                column: "LeagueId",
                principalTable: "Leagues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Created with raw SQL in InitialCreate, so the model does not know about it.
            migrationBuilder.Sql("EXEC sp_rename N'[Venues].[IX_venues_Location]', N'IX_Venues_Location', N'INDEX';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("EXEC sp_rename N'[Venues].[IX_Venues_Location]', N'IX_venues_Location', N'INDEX';");

            migrationBuilder.DropForeignKey(
                name: "FK_Fixtures_Leagues_LeagueId",
                table: "Fixtures");

            migrationBuilder.DropForeignKey(
                name: "FK_Fixtures_Seasons_SeasonId",
                table: "Fixtures");

            migrationBuilder.DropForeignKey(
                name: "FK_Fixtures_Sports_SportId",
                table: "Fixtures");

            migrationBuilder.DropForeignKey(
                name: "FK_Fixtures_Venues_VenueId",
                table: "Fixtures");

            migrationBuilder.DropForeignKey(
                name: "FK_Leagues_Sports_SportId",
                table: "Leagues");

            migrationBuilder.DropForeignKey(
                name: "FK_Seasons_Leagues_LeagueId",
                table: "Seasons");

            migrationBuilder.RenameTable(
                name: "Venues",
                newName: "venues");

            migrationBuilder.RenameTable(
                name: "Sports",
                newName: "sports");

            migrationBuilder.RenameTable(
                name: "Seasons",
                newName: "seasons");

            migrationBuilder.RenameTable(
                name: "Leagues",
                newName: "leagues");

            migrationBuilder.RenameTable(
                name: "Fixtures",
                newName: "fixtures");

            migrationBuilder.RenameTable(
                name: "OutboxMessages",
                newName: "outbox-messages");

            migrationBuilder.RenameIndex(
                name: "IX_Venues_ExternalProvider_Deleted",
                table: "venues",
                newName: "IX_venues_ExternalProvider_Deleted");

            migrationBuilder.RenameIndex(
                name: "IX_Venues_ExternalProvider",
                table: "venues",
                newName: "IX_venues_ExternalProvider");

            migrationBuilder.RenameIndex(
                name: "IX_Sports_ExternalProvider",
                table: "sports",
                newName: "IX_sports_ExternalProvider");

            migrationBuilder.RenameIndex(
                name: "IX_Seasons_LeagueId_UniqueCurrentSeason",
                table: "seasons",
                newName: "IX_seasons_LeagueId_UniqueCurrentSeason");

            migrationBuilder.RenameIndex(
                name: "IX_Seasons_LeagueId",
                table: "seasons",
                newName: "IX_seasons_LeagueId");

            migrationBuilder.RenameIndex(
                name: "IX_Leagues_SportId",
                table: "leagues",
                newName: "IX_leagues_SportId");

            migrationBuilder.RenameIndex(
                name: "IX_Leagues_ExternalProvider",
                table: "leagues",
                newName: "IX_leagues_ExternalProvider");

            migrationBuilder.RenameIndex(
                name: "IX_Leagues_ActiveMonitored_SportId",
                table: "leagues",
                newName: "IX_leagues_ActiveMonitored_SportId");

            migrationBuilder.RenameIndex(
                name: "IX_Fixtures_VenueId",
                table: "fixtures",
                newName: "IX_fixtures_VenueId");

            migrationBuilder.RenameIndex(
                name: "IX_Fixtures_StartDate",
                table: "fixtures",
                newName: "IX_fixtures_StartDate");

            migrationBuilder.RenameIndex(
                name: "IX_Fixtures_SportId",
                table: "fixtures",
                newName: "IX_fixtures_SportId");

            migrationBuilder.RenameIndex(
                name: "IX_Fixtures_SeasonId",
                table: "fixtures",
                newName: "IX_fixtures_SeasonId");

            migrationBuilder.RenameIndex(
                name: "IX_Fixtures_LeagueId",
                table: "fixtures",
                newName: "IX_fixtures_LeagueId");

            migrationBuilder.RenameIndex(
                name: "IX_Fixtures_ExternalProvider_Deleted",
                table: "fixtures",
                newName: "IX_fixtures_ExternalProvider_Deleted");

            migrationBuilder.RenameIndex(
                name: "IX_Fixtures_ExternalProvider",
                table: "fixtures",
                newName: "IX_fixtures_ExternalProvider");

            migrationBuilder.RenameIndex(
                name: "PK_Venues",
                table: "venues",
                newName: "PK_venues");

            migrationBuilder.RenameIndex(
                name: "PK_Sports",
                table: "sports",
                newName: "PK_sports");

            migrationBuilder.RenameIndex(
                name: "PK_Seasons",
                table: "seasons",
                newName: "PK_seasons");

            migrationBuilder.RenameIndex(
                name: "PK_Leagues",
                table: "leagues",
                newName: "PK_leagues");

            migrationBuilder.RenameIndex(
                name: "PK_Fixtures",
                table: "fixtures",
                newName: "PK_fixtures");

            migrationBuilder.RenameIndex(
                name: "PK_OutboxMessages",
                table: "outbox-messages",
                newName: "PK_outbox-messages");

            migrationBuilder.AddForeignKey(
                name: "FK_fixtures_leagues_LeagueId",
                table: "fixtures",
                column: "LeagueId",
                principalTable: "leagues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_fixtures_seasons_SeasonId",
                table: "fixtures",
                column: "SeasonId",
                principalTable: "seasons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_fixtures_sports_SportId",
                table: "fixtures",
                column: "SportId",
                principalTable: "sports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_fixtures_venues_VenueId",
                table: "fixtures",
                column: "VenueId",
                principalTable: "venues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_leagues_sports_SportId",
                table: "leagues",
                column: "SportId",
                principalTable: "sports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_seasons_leagues_LeagueId",
                table: "seasons",
                column: "LeagueId",
                principalTable: "leagues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
