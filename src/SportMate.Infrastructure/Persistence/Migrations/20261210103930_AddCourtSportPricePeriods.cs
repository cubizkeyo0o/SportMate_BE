using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportMate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourtSportPricePeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "court_sport_price_periods",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    court_sport_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    day_of_week = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    starts_at = table.Column<TimeOnly>(type: "time", nullable: false),
                    ends_at = table.Column<TimeOnly>(type: "time", nullable: false),
                    price_per_hour = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_court_sport_price_periods", x => x.id);
                    table.CheckConstraint("ck_court_sport_price_periods_day_of_week", "day_of_week BETWEEN 0 AND 6");
                    table.CheckConstraint("ck_court_sport_price_periods_price", "price_per_hour >= 0");
                    table.CheckConstraint("ck_court_sport_price_periods_time_range", "starts_at < ends_at");
                    table.ForeignKey(
                        name: "fk_court_sport_price_periods_court_sports_court_sport_id",
                        column: x => x.court_sport_id,
                        principalTable: "court_sports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_court_sport_price_periods_court_sport_id_day_of_week_starts_~",
                table: "court_sport_price_periods",
                columns: new[] { "court_sport_id", "day_of_week", "starts_at" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "court_sport_price_periods");
        }
    }
}
