using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SearchRobot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRootDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "root_domain",
                table: "crawled_pages",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "ix_crawled_pages_root_domain",
                table: "crawled_pages",
                column: "root_domain");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_crawled_pages_root_domain",
                table: "crawled_pages");

            migrationBuilder.DropColumn(
                name: "root_domain",
                table: "crawled_pages");
        }
    }
}
