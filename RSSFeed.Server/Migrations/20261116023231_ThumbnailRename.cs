using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSSFeed.Server.Migrations
{
    /// <inheritdoc />
    public partial class ThumbnailRename : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ThumbnailURL",
                table: "RSSItems",
                newName: "ThumbnailUrl");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ThumbnailUrl",
                table: "RSSItems",
                newName: "ThumbnailURL");
        }
    }
}
