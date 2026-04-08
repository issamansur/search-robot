using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SearchRobot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "crawled_pages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    source_url = table.Column<string>(type: "text", nullable: false),
                    content_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    title = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    keywords = table.Column<string>(type: "text", nullable: true),
                    language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    canonical_url = table.Column<string>(type: "text", nullable: true),
                    author = table.Column<string>(type: "text", nullable: true),
                    published_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    og_title = table.Column<string>(type: "text", nullable: true),
                    og_description = table.Column<string>(type: "text", nullable: true),
                    og_image = table.Column<string>(type: "text", nullable: true),
                    text_content = table.Column<string>(type: "text", nullable: false),
                    word_count = table.Column<int>(type: "integer", nullable: false),
                    content_size = table.Column<long>(type: "bigint", nullable: false),
                    links = table.Column<string>(type: "jsonb", nullable: false),
                    external_links = table.Column<string>(type: "jsonb", nullable: false),
                    internal_links = table.Column<string>(type: "jsonb", nullable: false),
                    images = table.Column<string>(type: "jsonb", nullable: false),
                    crawled_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    has_error = table.Column<bool>(type: "boolean", nullable: false),
                    error_message = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crawled_pages", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_crawled_pages_content_hash",
                table: "crawled_pages",
                column: "content_hash");

            migrationBuilder.CreateIndex(
                name: "ix_crawled_pages_crawled_at",
                table: "crawled_pages",
                column: "crawled_at");

            migrationBuilder.CreateIndex(
                name: "ix_crawled_pages_source_url",
                table: "crawled_pages",
                column: "source_url",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crawled_pages");
        }
    }
}
