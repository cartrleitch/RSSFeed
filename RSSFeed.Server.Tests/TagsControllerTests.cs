using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using System.Text.Json;
using static RSSFeed.Server.Tests.TestHelpers;

[TestClass]
public class TagsControllerTests
{
    static TagsController Sut(AppDbContext db, string userId = UserA) => new TagsController(db).AsUser(userId);

    [TestMethod]
    public async Task GetTags_CreatesSavedTagOnce_ForCaller()
    {
        await using var db = await CreateDbContextAsync();
        var sut = Sut(db);

        await sut.GetTag();
        var tags = (await sut.GetTag()).Value!.ToList();

        var saved = tags.Single();
        Assert.AreEqual("Saved", saved.Name);
        Assert.AreEqual(UserA, saved.UserId);
    }

    [TestMethod]
    public async Task GetTags_ReturnsOnlyCallersTags()
    {
        await using var db = await CreateDbContextAsync();
        await AddTagAsync(db, "Work");
        await AddTagAsync(db, "Private", UserB);

        var names = (await Sut(db).GetTag()).Value!.Select(t => t.Name).ToList();

        CollectionAssert.AreEquivalent(new[] { "Saved", "Work" }, names);
    }

    [TestMethod]
    public async Task GetTagById_OtherUsersTag_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();
        var theirs = await AddTagAsync(db, "Private", UserB);

        Assert.IsInstanceOfType<NotFoundResult>((await Sut(db).GetTag(theirs.Id)).Result);
    }

    [TestMethod]
    public void TagRequest_BindsFromClientPayload()
    {
        var request = JsonSerializer.Deserialize<TagRequest>("""{"name":"Work"}""", JsonSerializerOptions.Web);

        Assert.AreEqual("Work", request!.Name);
    }

    [TestMethod]
    public async Task PostTag_CreatesTrimmedTag_OwnedByCaller()
    {
        await using var db = await CreateDbContextAsync();

        var result = await Sut(db).PostTag(new("  Work "));

        var tag = (Tag)((CreatedAtActionResult)result.Result!).Value!;
        Assert.AreEqual("Work", tag.Name);
        Assert.AreEqual(UserA, tag.UserId);
        Assert.AreEqual(1, await db.Tags.CountAsync());
    }

    [TestMethod]
    public async Task PostTag_DuplicateNameIgnoringCase_ReturnsExisting()
    {
        await using var db = await CreateDbContextAsync();
        var existing = await AddTagAsync(db, "Work");

        var result = await Sut(db).PostTag(new("work"));

        Assert.AreEqual(existing.Id, result.Value!.Id);
        Assert.AreEqual(1, await db.Tags.CountAsync());
    }

    [TestMethod]
    public async Task PostTag_SameNameAsAnotherUsersTag_CreatesSeparateTag()
    {
        await using var db = await CreateDbContextAsync();
        await AddTagAsync(db, "Work", UserB);

        var result = await Sut(db).PostTag(new("Work"));

        Assert.IsInstanceOfType<CreatedAtActionResult>(result.Result);
        Assert.AreEqual(2, await db.Tags.CountAsync(t => t.Name == "Work"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public async Task PostTag_BlankName_ReturnsBadRequest(string name)
    {
        await using var db = await CreateDbContextAsync();

        var result = await Sut(db).PostTag(new(name));

        Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
        Assert.AreEqual(0, await db.Tags.CountAsync());
    }

    [TestMethod]
    public async Task PostTag_NullName_ReturnsBadRequest()
    {
        await using var db = await CreateDbContextAsync();

        Assert.IsInstanceOfType<BadRequestObjectResult>((await Sut(db).PostTag(new(null))).Result);
    }

    [TestMethod]
    public async Task PutTag_RenamesOwnTag()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Old");

        var result = await Sut(db).PutTag(tag.Id, new(" New "));

        Assert.IsInstanceOfType<NoContentResult>(result);
        Assert.AreEqual("New", (await db.Tags.SingleAsync()).Name);
    }

    [TestMethod]
    public async Task PutTag_OtherUsersTag_ReturnsNotFound_AndLeavesItUnchanged()
    {
        await using var db = await CreateDbContextAsync();
        var theirs = await AddTagAsync(db, "Theirs", UserB);

        var result = await Sut(db).PutTag(theirs.Id, new("Hijacked"));

        Assert.IsInstanceOfType<NotFoundResult>(result);
        Assert.AreEqual("Theirs", (await db.Tags.SingleAsync()).Name);
    }

    [TestMethod]
    public async Task PutTag_NameUsedByAnotherOfMyTags_ReturnsConflict()
    {
        await using var db = await CreateDbContextAsync();
        await AddTagAsync(db, "Taken");
        var tag = await AddTagAsync(db, "Mine");

        Assert.IsInstanceOfType<ConflictObjectResult>(await Sut(db).PutTag(tag.Id, new("taken")));
    }

    [TestMethod]
    public async Task PutTag_BlankName_ReturnsBadRequest()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Mine");

        Assert.IsInstanceOfType<BadRequestObjectResult>(await Sut(db).PutTag(tag.Id, new(" ")));
    }

    [TestMethod]
    public async Task DeleteTag_DeletesSoloItems_WhoseOnlyTagIsDeleted()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Doomed");
        var item = await AddItemAsync(db, "solo");
        await AddItemTagAsync(db, item.Id, tag.Id);

        var result = await Sut(db).DeleteTag(tag.Id);

        Assert.IsInstanceOfType<NoContentResult>(result);
        Assert.AreEqual(0, await db.RSSItems.CountAsync());
        Assert.IsFalse(await db.Tags.AnyAsync(t => t.Id == tag.Id));
    }

    [TestMethod]
    public async Task DeleteTag_KeepsSoloItems_ThatHaveAnotherTag()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Doomed");
        var other = await AddTagAsync(db, "Other");
        var item = await AddItemAsync(db, "solo");
        await AddItemTagAsync(db, item.Id, tag.Id);
        await AddItemTagAsync(db, item.Id, other.Id);

        await Sut(db).DeleteTag(tag.Id);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
        Assert.AreEqual(1, await db.RSSItemTags.CountAsync(t => t.RSSItemId == item.Id && t.TagId == other.Id));
    }

    [TestMethod]
    public async Task DeleteTag_KeepsFeedItems()
    {
        await using var db = await CreateDbContextAsync();
        var feed = await AddFeedAsync(db);
        var tag = await AddTagAsync(db, "Doomed");
        var item = await AddItemAsync(db, "fed", feed.Id);
        await AddItemTagAsync(db, item.Id, tag.Id);

        await Sut(db).DeleteTag(tag.Id);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
    }

    [TestMethod]
    public async Task DeleteTag_DoesNotTouchUnrelatedUntaggedSoloItems()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Doomed");
        await AddItemAsync(db, "unrelated");

        await Sut(db).DeleteTag(tag.Id);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
    }

    [TestMethod]
    public async Task DeleteTag_UnknownId_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();

        Assert.IsInstanceOfType<NotFoundResult>(await Sut(db).DeleteTag(Guid.NewGuid()));
    }

    [TestMethod]
    public async Task DeleteTag_OtherUsersTag_ReturnsNotFound_AndKeepsTagAndItems()
    {
        await using var db = await CreateDbContextAsync();
        var theirs = await AddTagAsync(db, "Theirs", UserB);
        var item = await AddItemAsync(db, "solo", userId: UserB);
        await AddItemTagAsync(db, item.Id, theirs.Id);

        var result = await Sut(db).DeleteTag(theirs.Id);

        Assert.IsInstanceOfType<NotFoundResult>(result);
        Assert.AreEqual(1, await db.Tags.CountAsync());
        Assert.AreEqual(1, await db.RSSItems.CountAsync());
    }
}