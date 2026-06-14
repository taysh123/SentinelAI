using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiAnalysis.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CreatePlatformSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "platform_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ai_mode_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_platform_settings", x => x.id);
                });

            // Seed the singleton settings row — AI mode OFF by default.
            migrationBuilder.Sql("""
                INSERT INTO platform_settings (id, ai_mode_enabled, updated_at)
                VALUES ('00000000-0000-0000-0000-000000000001', FALSE, NOW())
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "platform_settings");
        }
    }
}
