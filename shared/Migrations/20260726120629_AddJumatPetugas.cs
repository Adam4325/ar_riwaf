using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AlRiwaf.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddJumatPetugas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "jumat_petugas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Tanggal = table.Column<DateOnly>(type: "date", nullable: false),
                    Imam = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Bilal = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Muadzin = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Catatan = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jumat_petugas", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_jumat_petugas_Tanggal",
                table: "jumat_petugas",
                column: "Tanggal",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "jumat_petugas");
        }
    }
}
