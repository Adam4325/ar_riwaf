using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AlRiwaf.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "donasi_settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Judul = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Deskripsi = table.Column<string>(type: "text", nullable: false),
                    QrisFile = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_donasi_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "hero_sections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BadgeText = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TeksArab = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Judul = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Deskripsi = table.Column<string>(type: "text", nullable: false),
                    Cta1Teks = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Cta1Url = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Cta2Teks = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Cta2Url = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    BackgroundFile = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Urutan = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hero_sections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "laporan_kas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PeriodeBulan = table.Column<int>(type: "integer", nullable: false),
                    PeriodeTahun = table.Column<int>(type: "integer", nullable: false),
                    TotalMasuk = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalKeluar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Saldo = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    KetMasuk = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    KetKeluar = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    KetSaldo = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_laporan_kas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "menus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Judul = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Url = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Tipe = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ParentId = table.Column<int>(type: "integer", nullable: true),
                    Urutan = table.Column<int>(type: "integer", nullable: false),
                    Icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_menus_menus_ParentId",
                        column: x => x.ParentId,
                        principalTable: "menus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "programs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Kategori = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Judul = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Deskripsi = table.Column<string>(type: "text", nullable: false),
                    IconFile = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Jadwal = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Lokasi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Urutan = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_programs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "rekening_donasi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    NamaBank = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NoRekening = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AtasNama = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Urutan = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rekening_donasi", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "site_settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    NamaMasjid = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Tagline = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Alamat = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Telepon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    LogoFile = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    DeskripsiFooter = table.Column<string>(type: "text", nullable: false),
                    LayananPengurus = table.Column<string>(type: "text", nullable: false),
                    CopyrightText = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    KotaShalat = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NegaraShalat = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_site_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Username = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    NamaLengkap = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    LevelAkses = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_menus_ParentId",
                table: "menus",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_users_Username",
                table: "users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "donasi_settings");

            migrationBuilder.DropTable(
                name: "hero_sections");

            migrationBuilder.DropTable(
                name: "laporan_kas");

            migrationBuilder.DropTable(
                name: "menus");

            migrationBuilder.DropTable(
                name: "programs");

            migrationBuilder.DropTable(
                name: "rekening_donasi");

            migrationBuilder.DropTable(
                name: "site_settings");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
