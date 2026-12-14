using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSSFeed.Server.Migrations
{
    /// <inheritdoc />
    public partial class RSSItemDuration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DurationSeconds",
                table: "RSSItems",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DurationSeconds",
                table: "RSSItems");
        }
    }
}
