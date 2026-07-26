using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AlRiwaf.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRideHailing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "driver_profiles",
                columns: table => new
                {
                    AppUserId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CatatanAdmin = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_driver_profiles", x => x.AppUserId);
                    table.ForeignKey(
                        name: "FK_driver_profiles_app_users_AppUserId",
                        column: x => x.AppUserId,
                        principalTable: "app_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ride_fare_rules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    BaseFare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PerKm = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    MinFare = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    MatchRadiusMinMeters = table.Column<int>(type: "integer", nullable: false),
                    MatchRadiusMaxMeters = table.Column<int>(type: "integer", nullable: false),
                    MatchRadiusMeters = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ride_fare_rules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ride_orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PassengerId = table.Column<int>(type: "integer", nullable: false),
                    DriverId = table.Column<int>(type: "integer", nullable: true),
                    PickupLat = table.Column<double>(type: "double precision", nullable: false),
                    PickupLng = table.Column<double>(type: "double precision", nullable: false),
                    PickupLabel = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    DestLat = table.Column<double>(type: "double precision", nullable: false),
                    DestLng = table.Column<double>(type: "double precision", nullable: false),
                    DestLabel = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    DistanceKm = table.Column<double>(type: "double precision", nullable: false),
                    FareAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PaymentMethod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ride_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ride_orders_app_users_DriverId",
                        column: x => x.DriverId,
                        principalTable: "app_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ride_orders_app_users_PassengerId",
                        column: x => x.PassengerId,
                        principalTable: "app_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_profiles",
                columns: table => new
                {
                    AppUserId = table.Column<int>(type: "integer", nullable: false),
                    FotoProfilFile = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    FotoKtpFile = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    TanggalLahir = table.Column<DateOnly>(type: "date", nullable: true),
                    AlamatKtp = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    JenisKelamin = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    Nik = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ProfileCompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_profiles", x => x.AppUserId);
                    table.ForeignKey(
                        name: "FK_user_profiles_app_users_AppUserId",
                        column: x => x.AppUserId,
                        principalTable: "app_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "driver_presences",
                columns: table => new
                {
                    AppUserId = table.Column<int>(type: "integer", nullable: false),
                    IsOnline = table.Column<bool>(type: "boolean", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_driver_presences", x => x.AppUserId);
                    table.ForeignKey(
                        name: "FK_driver_presences_driver_profiles_AppUserId",
                        column: x => x.AppUserId,
                        principalTable: "driver_profiles",
                        principalColumn: "AppUserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "driver_vehicles",
                columns: table => new
                {
                    AppUserId = table.Column<int>(type: "integer", nullable: false),
                    Jenis = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    NomorPolisi = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Merk = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Tipe = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Tahun = table.Column<int>(type: "integer", nullable: true),
                    Warna = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    NomorRangka = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    NomorMesin = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    FotoStnkFile = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_driver_vehicles", x => x.AppUserId);
                    table.ForeignKey(
                        name: "FK_driver_vehicles_driver_profiles_AppUserId",
                        column: x => x.AppUserId,
                        principalTable: "driver_profiles",
                        principalColumn: "AppUserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ride_infaks",
                columns: table => new
                {
                    RideOrderId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PaidAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EmailSent = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ride_infaks", x => x.RideOrderId);
                    table.ForeignKey(
                        name: "FK_ride_infaks_ride_orders_RideOrderId",
                        column: x => x.RideOrderId,
                        principalTable: "ride_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ride_location_pings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RideOrderId = table.Column<int>(type: "integer", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ride_location_pings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ride_location_pings_ride_orders_RideOrderId",
                        column: x => x.RideOrderId,
                        principalTable: "ride_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_driver_presences_IsOnline_UpdatedAt",
                table: "driver_presences",
                columns: new[] { "IsOnline", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_driver_profiles_Status",
                table: "driver_profiles",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ride_location_pings_RideOrderId_RecordedAt",
                table: "ride_location_pings",
                columns: new[] { "RideOrderId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ride_orders_DriverId_CreatedAt",
                table: "ride_orders",
                columns: new[] { "DriverId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ride_orders_PassengerId_CreatedAt",
                table: "ride_orders",
                columns: new[] { "PassengerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ride_orders_Status_CreatedAt",
                table: "ride_orders",
                columns: new[] { "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "driver_presences");

            migrationBuilder.DropTable(
                name: "driver_vehicles");

            migrationBuilder.DropTable(
                name: "ride_fare_rules");

            migrationBuilder.DropTable(
                name: "ride_infaks");

            migrationBuilder.DropTable(
                name: "ride_location_pings");

            migrationBuilder.DropTable(
                name: "user_profiles");

            migrationBuilder.DropTable(
                name: "driver_profiles");

            migrationBuilder.DropTable(
                name: "ride_orders");
        }
    }
}
