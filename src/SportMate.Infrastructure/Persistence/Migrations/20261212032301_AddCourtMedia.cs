using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportMate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourtMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "court_media",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    court_id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    court_unit_id = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci"),
                    kind = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    storage_key = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    external_url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    caption = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    credit = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_court_media", x => x.id);
                    table.CheckConstraint("ck_court_media_kind", "kind IN (1, 2)");
                    table.CheckConstraint("ck_court_media_source", "(storage_key IS NULL AND external_url IS NOT NULL) OR (storage_key IS NOT NULL AND external_url IS NULL)");
                    table.CheckConstraint("ck_court_media_video_link", "kind = 1 OR external_url IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_court_media_court_units_court_unit_id",
                        column: x => x.court_unit_id,
                        principalTable: "court_units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_court_media_courts_court_id",
                        column: x => x.court_id,
                        principalTable: "courts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_court_media_court_id_court_unit_id_sort_order",
                table: "court_media",
                columns: new[] { "court_id", "court_unit_id", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "ix_court_media_court_unit_id",
                table: "court_media",
                column: "court_unit_id");

            migrationBuilder.CreateIndex(
                name: "ix_court_media_storage_key",
                table: "court_media",
                column: "storage_key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "court_media");
        }
    }
}
