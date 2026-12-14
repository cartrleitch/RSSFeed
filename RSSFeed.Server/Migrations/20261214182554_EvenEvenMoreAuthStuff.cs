using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSSFeed.Server.Migrations
{
    /// <inheritdoc />
    public partial class EvenEvenMoreAuthStuff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_UserFeed",
                table: "UserFeed");

            migrationBuilder.RenameTable(
                name: "UserFeed",
                newName: "UserFeeds");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UserFeeds",
                table: "UserFeeds",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_UserFeeds_FeedId",
                table: "UserFeeds",
                column: "FeedId");

            migrationBuilder.CreateIndex(
                name: "IX_UserFeeds_UserId_FeedId",
                table: "UserFeeds",
                columns: new[] { "UserId", "FeedId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_UserFeeds_AspNetUsers_UserId",
                table: "UserFeeds",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UserFeeds_Feeds_FeedId",
                table: "UserFeeds",
                column: "FeedId",
                principalTable: "Feeds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserFeeds_AspNetUsers_UserId",
                table: "UserFeeds");

            migrationBuilder.DropForeignKey(
                name: "FK_UserFeeds_Feeds_FeedId",
                table: "UserFeeds");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UserFeeds",
                table: "UserFeeds");

            migrationBuilder.DropIndex(
                name: "IX_UserFeeds_FeedId",
                table: "UserFeeds");

            migrationBuilder.DropIndex(
                name: "IX_UserFeeds_UserId_FeedId",
                table: "UserFeeds");

            migrationBuilder.RenameTable(
                name: "UserFeeds",
                newName: "UserFeed");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UserFeed",
                table: "UserFeed",
                column: "Id");
        }
    }
}
