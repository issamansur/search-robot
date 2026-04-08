using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SearchRobot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDomainColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ReferrerUrl",
                table: "crawled_pages",
                newName: "referrer_url");

            migrationBuilder.AddColumn<string>(
                name: "domain",
                table: "crawled_pages",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "ix_crawled_pages_domain",
                table: "crawled_pages",
                column: "domain");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_crawled_pages_domain",
                table: "crawled_pages");

            migrationBuilder.DropColumn(
                name: "domain",
                table: "crawled_pages");

            migrationBuilder.RenameColumn(
                name: "referrer_url",
                table: "crawled_pages",
                newName: "ReferrerUrl");
        }
    }
}
