using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SearchRobot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHtmlStorageKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HtmlStorageKey",
                table: "crawled_pages",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HtmlStorageKey",
                table: "crawled_pages");
        }
    }
}
