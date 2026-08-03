using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlRiwaf.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSiteSeoFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CanonicalBaseUrl",
                table: "site_settings",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeoDescription",
                table: "site_settings",
                type: "character varying(320)",
                maxLength: 320,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeoKeywords",
                table: "site_settings",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeoTitle",
                table: "site_settings",
                type: "character varying(180)",
                maxLength: 180,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CanonicalBaseUrl",
                table: "site_settings");

            migrationBuilder.DropColumn(
                name: "SeoDescription",
                table: "site_settings");

            migrationBuilder.DropColumn(
                name: "SeoKeywords",
                table: "site_settings");

            migrationBuilder.DropColumn(
                name: "SeoTitle",
                table: "site_settings");
        }
    }
}
