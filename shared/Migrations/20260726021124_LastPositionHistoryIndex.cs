using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlRiwaf.Data.Migrations
{
    /// <inheritdoc />
    public partial class LastPositionHistoryIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_last_position_driver_id",
                table: "last_position");

            migrationBuilder.DropIndex(
                name: "IX_last_position_gps_time",
                table: "last_position");

            migrationBuilder.DropIndex(
                name: "IX_last_position_order_id",
                table: "last_position");

            migrationBuilder.CreateIndex(
                name: "IX_last_position_driver_id_gps_time",
                table: "last_position",
                columns: new[] { "driver_id", "gps_time" });

            migrationBuilder.CreateIndex(
                name: "IX_last_position_order_id_gps_time",
                table: "last_position",
                columns: new[] { "order_id", "gps_time" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_last_position_driver_id_gps_time",
                table: "last_position");

            migrationBuilder.DropIndex(
                name: "IX_last_position_order_id_gps_time",
                table: "last_position");

            migrationBuilder.CreateIndex(
                name: "IX_last_position_driver_id",
                table: "last_position",
                column: "driver_id");

            migrationBuilder.CreateIndex(
                name: "IX_last_position_gps_time",
                table: "last_position",
                column: "gps_time");

            migrationBuilder.CreateIndex(
                name: "IX_last_position_order_id",
                table: "last_position",
                column: "order_id",
                unique: true);
        }
    }
}
