using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSSFeed.Server.Migrations
{
    /// <inheritdoc />
    public partial class SoloItemGuidIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_RSSItems_FeedGuid",
                table: "RSSItems",
                column: "FeedGuid",
                unique: true,
                filter: "\"FeedId\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RSSItems_FeedGuid",
                table: "RSSItems");
        }
    }
}
