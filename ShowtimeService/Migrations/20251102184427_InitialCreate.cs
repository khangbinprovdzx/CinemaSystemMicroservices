using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShowtimeService.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Showtimes",
                columns: table => new
                {
                    ShowtimeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MovieId = table.Column<int>(type: "int", nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    CinemaId = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BasePrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    TotalSeats = table.Column<int>(type: "int", nullable: false),
                    SoldSeats = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ReservedSeats = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    AvailableSeats = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Showtimes", x => x.ShowtimeId);
                });

            migrationBuilder.CreateTable(
                name: "ShowtimeSeats",
                columns: table => new
                {
                    ShowtimeSeatId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShowtimeId = table.Column<int>(type: "int", nullable: false),
                    SeatTemplateId = table.Column<int>(type: "int", nullable: false),
                    SeatRow = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    SeatNumber = table.Column<int>(type: "int", nullable: false),
                    SeatLabel = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SeatType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SeatExtraPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValue: 0m),
                    FinalPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Available"),
                    ReservedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReservedUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReservedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    BookingId = table.Column<int>(type: "int", nullable: true),
                    SoldAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShowtimeSeats", x => x.ShowtimeSeatId);
                    table.ForeignKey(
                        name: "FK_ShowtimeSeats_Showtimes_ShowtimeId",
                        column: x => x.ShowtimeId,
                        principalTable: "Showtimes",
                        principalColumn: "ShowtimeId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Showtime_CinemaId",
                table: "Showtimes",
                column: "CinemaId");

            migrationBuilder.CreateIndex(
                name: "IX_Showtime_Movie_Time_Cinema",
                table: "Showtimes",
                columns: new[] { "MovieId", "StartTime", "CinemaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Showtime_MovieId",
                table: "Showtimes",
                column: "MovieId");

            migrationBuilder.CreateIndex(
                name: "IX_Showtime_Room_TimeRange",
                table: "Showtimes",
                columns: new[] { "RoomId", "StartTime", "EndTime" });

            migrationBuilder.CreateIndex(
                name: "IX_Showtime_RoomId",
                table: "Showtimes",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_Showtime_StartTime",
                table: "Showtimes",
                column: "StartTime");

            migrationBuilder.CreateIndex(
                name: "IX_Showtime_Status",
                table: "Showtimes",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ShowtimeSeat_BookingId",
                table: "ShowtimeSeats",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_ShowtimeSeat_ReservedByUserId",
                table: "ShowtimeSeats",
                column: "ReservedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ShowtimeSeat_SeatTemplateId",
                table: "ShowtimeSeats",
                column: "SeatTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_ShowtimeSeat_Showtime_SeatTemplate_Unique",
                table: "ShowtimeSeats",
                columns: new[] { "ShowtimeId", "SeatTemplateId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShowtimeSeat_Showtime_Status",
                table: "ShowtimeSeats",
                columns: new[] { "ShowtimeId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ShowtimeSeat_ShowtimeId",
                table: "ShowtimeSeats",
                column: "ShowtimeId");

            migrationBuilder.CreateIndex(
                name: "IX_ShowtimeSeat_Status",
                table: "ShowtimeSeats",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShowtimeSeats");

            migrationBuilder.DropTable(
                name: "Showtimes");
        }
    }
}
