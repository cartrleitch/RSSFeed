using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSSFeed.Server.Migrations
{
    /// <inheritdoc />
    public partial class EvenMoreAuthStuff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tags_Name",
                table: "Tags");

            migrationBuilder.DropIndex(
                name: "IX_RSSItems_FeedGuid",
                table: "RSSItems");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "UserFeed",
                type: "text",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.CreateIndex(
                name: "IX_Tags_UserId_Name",
                table: "Tags",
                columns: new[] { "UserId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RSSItems_UserId_FeedGuid",
                table: "RSSItems",
                columns: new[] { "UserId", "FeedGuid" },
                unique: true,
                filter: "\"FeedId\" IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_RSSItems_AspNetUsers_UserId",
                table: "RSSItems",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Tags_AspNetUsers_UserId",
                table: "Tags",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RSSItems_AspNetUsers_UserId",
                table: "RSSItems");

            migrationBuilder.DropForeignKey(
                name: "FK_Tags_AspNetUsers_UserId",
                table: "Tags");

            migrationBuilder.DropIndex(
                name: "IX_Tags_UserId_Name",
                table: "Tags");

            migrationBuilder.DropIndex(
                name: "IX_RSSItems_UserId_FeedGuid",
                table: "RSSItems");

            migrationBuilder.AlterColumn<int>(
                name: "UserId",
                table: "UserFeed",
                type: "integer",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.CreateIndex(
                name: "IX_Tags_Name",
                table: "Tags",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RSSItems_FeedGuid",
                table: "RSSItems",
                column: "FeedGuid",
                unique: true,
                filter: "\"FeedId\" IS NULL");
        }
    }
}
