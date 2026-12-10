using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportMate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourtUnits : Migration
    {
        /// <summary>
        /// Turns each court-sport into a court unit of its venue, keeping its id, price, price periods and
        /// bookings: the tables and columns are renamed rather than recreated, and each court unit is named after
        /// its sport (unique per venue, since a venue had each sport at most once).
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "fk_bookings_court_sports_court_sport_id_court_id", table: "bookings");
            migrationBuilder.DropForeignKey(
                name: "fk_court_sport_price_periods_court_sports_court_sport_id", table: "court_sport_price_periods");
            migrationBuilder.DropForeignKey(name: "fk_court_sports_courts_court_id", table: "court_sports");
            migrationBuilder.DropForeignKey(name: "fk_court_sports_sports_sport_id", table: "court_sports");
            migrationBuilder.DropCheckConstraint(name: "ck_court_sports_price_per_hour", table: "court_sports");
            migrationBuilder.DropCheckConstraint(
                name: "ck_court_sport_price_periods_day_of_week", table: "court_sport_price_periods");
            migrationBuilder.DropCheckConstraint(name: "ck_court_sport_price_periods_price", table: "court_sport_price_periods");
            migrationBuilder.DropCheckConstraint(
                name: "ck_court_sport_price_periods_time_range", table: "court_sport_price_periods");

            // court_sports -> court_units, with a name.
            migrationBuilder.RenameTable(name: "court_sports", newName: "court_units");
            migrationBuilder.AddColumn<string>(
                    name: "name",
                    table: "court_units",
                    type: "varchar(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");
            migrationBuilder.Sql("UPDATE court_units cu JOIN sports s ON s.id = cu.sport_id SET cu.name = s.name;");
            migrationBuilder.AlterColumn<string>(
                    name: "name",
                    table: "court_units",
                    type: "varchar(100)",
                    maxLength: 100,
                    nullable: false,
                    oldClrType: typeof(string),
                    oldType: "varchar(100)",
                    oldMaxLength: 100,
                    oldDefaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
            migrationBuilder.CreateIndex(
                name: "ix_court_units_court_id_name", table: "court_units", columns: new[] { "court_id", "name" }, unique: true);
            migrationBuilder.DropIndex(name: "ix_court_sports_court_id_sport_id", table: "court_units");
            migrationBuilder.RenameIndex(name: "ix_court_sports_sport_id", table: "court_units", newName: "ix_court_units_sport_id");
            migrationBuilder.RenameIndex(
                name: "ak_court_sports_id_court_id", table: "court_units", newName: "ak_court_units_id_court_id");

            // court_sport_price_periods -> court_unit_price_periods.
            migrationBuilder.RenameTable(name: "court_sport_price_periods", newName: "court_unit_price_periods");
            migrationBuilder.RenameColumn(name: "court_sport_id", table: "court_unit_price_periods", newName: "court_unit_id");
            migrationBuilder.RenameIndex(
                name: "ix_court_sport_price_periods_court_sport_id_day_of_week_starts_~",
                table: "court_unit_price_periods",
                newName: "ix_court_unit_price_periods_court_unit_id_day_of_week_starts_at");

            // bookings.court_sport_id -> court_unit_id; overlap checks are now per court unit.
            migrationBuilder.RenameColumn(name: "court_sport_id", table: "bookings", newName: "court_unit_id");
            migrationBuilder.RenameIndex(
                name: "ix_bookings_court_sport_id_court_id", table: "bookings", newName: "ix_bookings_court_unit_id_court_id");
            migrationBuilder.CreateIndex(
                name: "ix_bookings_court_unit_id_starts_at_utc_ends_at_utc",
                table: "bookings",
                columns: new[] { "court_unit_id", "starts_at_utc", "ends_at_utc" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_court_units_price_per_hour", table: "court_units", sql: "price_per_hour >= 0");
            migrationBuilder.AddCheckConstraint(
                name: "ck_court_unit_price_periods_day_of_week", table: "court_unit_price_periods", sql: "day_of_week BETWEEN 0 AND 6");
            migrationBuilder.AddCheckConstraint(
                name: "ck_court_unit_price_periods_price", table: "court_unit_price_periods", sql: "price_per_hour >= 0");
            migrationBuilder.AddCheckConstraint(
                name: "ck_court_unit_price_periods_time_range", table: "court_unit_price_periods", sql: "starts_at < ends_at");
            migrationBuilder.AddForeignKey(
                name: "fk_court_units_courts_court_id",
                table: "court_units",
                column: "court_id",
                principalTable: "courts",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(
                name: "fk_court_units_sports_sport_id",
                table: "court_units",
                column: "sport_id",
                principalTable: "sports",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(
                name: "fk_court_unit_price_periods_court_units_court_unit_id",
                table: "court_unit_price_periods",
                column: "court_unit_id",
                principalTable: "court_units",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
            migrationBuilder.AddForeignKey(
                name: "fk_bookings_court_units_court_unit_id_court_id",
                table: "bookings",
                columns: new[] { "court_unit_id", "court_id" },
                principalTable: "court_units",
                principalColumns: new[] { "id", "court_id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <summary>
        /// Reverses <see cref="Up"/>. Fails if a venue has two court units of the same sport, which the old schema
        /// cannot represent.
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "fk_bookings_court_units_court_unit_id_court_id", table: "bookings");
            migrationBuilder.DropForeignKey(
                name: "fk_court_unit_price_periods_court_units_court_unit_id", table: "court_unit_price_periods");
            migrationBuilder.DropForeignKey(name: "fk_court_units_courts_court_id", table: "court_units");
            migrationBuilder.DropForeignKey(name: "fk_court_units_sports_sport_id", table: "court_units");
            migrationBuilder.DropCheckConstraint(name: "ck_court_units_price_per_hour", table: "court_units");
            migrationBuilder.DropCheckConstraint(
                name: "ck_court_unit_price_periods_day_of_week", table: "court_unit_price_periods");
            migrationBuilder.DropCheckConstraint(name: "ck_court_unit_price_periods_price", table: "court_unit_price_periods");
            migrationBuilder.DropCheckConstraint(
                name: "ck_court_unit_price_periods_time_range", table: "court_unit_price_periods");

            migrationBuilder.DropIndex(name: "ix_bookings_court_unit_id_starts_at_utc_ends_at_utc", table: "bookings");
            migrationBuilder.RenameIndex(
                name: "ix_bookings_court_unit_id_court_id", table: "bookings", newName: "ix_bookings_court_sport_id_court_id");
            migrationBuilder.RenameColumn(name: "court_unit_id", table: "bookings", newName: "court_sport_id");

            migrationBuilder.RenameIndex(
                name: "ix_court_unit_price_periods_court_unit_id_day_of_week_starts_at",
                table: "court_unit_price_periods",
                newName: "ix_court_sport_price_periods_court_sport_id_day_of_week_starts_~");
            migrationBuilder.RenameColumn(name: "court_unit_id", table: "court_unit_price_periods", newName: "court_sport_id");
            migrationBuilder.RenameTable(name: "court_unit_price_periods", newName: "court_sport_price_periods");

            migrationBuilder.RenameIndex(
                name: "ak_court_units_id_court_id", table: "court_units", newName: "ak_court_sports_id_court_id");
            migrationBuilder.RenameIndex(name: "ix_court_units_sport_id", table: "court_units", newName: "ix_court_sports_sport_id");
            migrationBuilder.CreateIndex(
                name: "ix_court_sports_court_id_sport_id",
                table: "court_units",
                columns: new[] { "court_id", "sport_id" },
                unique: true);
            migrationBuilder.DropIndex(name: "ix_court_units_court_id_name", table: "court_units");
            migrationBuilder.DropColumn(name: "name", table: "court_units");
            migrationBuilder.RenameTable(name: "court_units", newName: "court_sports");

            migrationBuilder.AddCheckConstraint(
                name: "ck_court_sports_price_per_hour", table: "court_sports", sql: "price_per_hour >= 0");
            migrationBuilder.AddCheckConstraint(
                name: "ck_court_sport_price_periods_day_of_week", table: "court_sport_price_periods", sql: "day_of_week BETWEEN 0 AND 6");
            migrationBuilder.AddCheckConstraint(
                name: "ck_court_sport_price_periods_price", table: "court_sport_price_periods", sql: "price_per_hour >= 0");
            migrationBuilder.AddCheckConstraint(
                name: "ck_court_sport_price_periods_time_range", table: "court_sport_price_periods", sql: "starts_at < ends_at");
            migrationBuilder.AddForeignKey(
                name: "fk_court_sports_courts_court_id",
                table: "court_sports",
                column: "court_id",
                principalTable: "courts",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(
                name: "fk_court_sports_sports_sport_id",
                table: "court_sports",
                column: "sport_id",
                principalTable: "sports",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(
                name: "fk_court_sport_price_periods_court_sports_court_sport_id",
                table: "court_sport_price_periods",
                column: "court_sport_id",
                principalTable: "court_sports",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
            migrationBuilder.AddForeignKey(
                name: "fk_bookings_court_sports_court_sport_id_court_id",
                table: "bookings",
                columns: new[] { "court_sport_id", "court_id" },
                principalTable: "court_sports",
                principalColumns: new[] { "id", "court_id" },
                onDelete: ReferentialAction.Restrict);
        }
    }
}
