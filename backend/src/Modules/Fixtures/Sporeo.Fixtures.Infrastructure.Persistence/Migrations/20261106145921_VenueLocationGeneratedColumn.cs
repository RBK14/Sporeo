using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace Sporeo.Fixtures.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Turns <c>venues.location</c> into a STORED generated column computed from the coordinates.
    /// PostgreSQL cannot convert a plain column, so it is dropped and added again (the existing rows are computed
    /// on <c>ADD COLUMN</c>) and the GiST index is recreated.
    /// </summary>
    public partial class VenueLocationGeneratedColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Point>(
                name: "location",
                table: "venues",
                type: "geography (point, 4326)",
                nullable: true,
                computedColumnSql: "ST_SetSRID(ST_MakePoint(longitude::double precision, latitude::double precision), 4326)::geography",
                stored: true,
                oldClrType: typeof(Point),
                oldType: "geography (point, 4326)",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Point>(
                name: "location",
                table: "venues",
                type: "geography (point, 4326)",
                nullable: true,
                oldClrType: typeof(Point),
                oldType: "geography (point, 4326)",
                oldNullable: true,
                oldComputedColumnSql: "ST_SetSRID(ST_MakePoint(longitude::double precision, latitude::double precision), 4326)::geography");

            // The column is recreated as a plain one, so it is filled from the coordinates again.
            migrationBuilder.Sql("""
                UPDATE venues
                SET location = ST_SetSRID(ST_MakePoint(longitude::double precision, latitude::double precision), 4326)::geography
                WHERE latitude IS NOT NULL AND longitude IS NOT NULL;
                """);
        }
    }
}
