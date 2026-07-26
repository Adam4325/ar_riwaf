using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AlRiwaf.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLastPosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "last_position",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    driver_id = table.Column<int>(type: "integer", nullable: false),
                    order_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    jenis_kendaraan = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    lat = table.Column<double>(type: "double precision", nullable: false),
                    lon = table.Column<double>(type: "double precision", nullable: false),
                    gps_time = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    addr = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    speed = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_last_position", x => x.Id);
                });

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "last_position");
        }
    }
}
