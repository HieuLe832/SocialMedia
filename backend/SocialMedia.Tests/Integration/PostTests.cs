using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;
using System.Text.Json;
using SocialMedia.Api.Features.Posts;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Tests.Integration;

public sealed class PostTests : ApiTest
{
    private readonly CommandCounter commandCounter = new();
    protected override DbCommandInterceptor CommandInterceptor => commandCounter;

    [Fact]
    public async Task Post_image_can_be_replaced_removed_and_only_read_with_post_visibility()
    {
        var (owner, alice, _) = await Register("image_alice");
        var (_, bob, _) = await Register("image_bob");
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/wN8AAAAASUVORK5CYII=");
        var webp = Convert.FromHexString("524946460000000057454250");
        await Expect(alice, "POST", "/posts", 400, new WritePostRequest("invalid", new byte[16]));
        await Expect(alice, "POST", "/posts", 400, new WritePostRequest("large", new byte[2 * 1024 * 1024 + 1]));
        var post = await Json<PostResponse>(alice, "POST", "/posts", 201, new WritePostRequest("photo", png));
        Assert.True(post.HasImage);
        var path = $"/posts/{post.Id}";
        await Expect(Client(), "GET", path + "/image", 401);
        using (var image = await Send(bob, "GET", path + "/image", 200))
        {
            Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
            Assert.Equal("nosniff", Assert.Single(image.Headers.GetValues("X-Content-Type-Options")));
            Assert.True(image.Headers.CacheControl!.NoStore);
            Assert.Equal(png, await image.Content.ReadAsByteArrayAsync());
        }
        await Expect(bob, "PATCH", path, 403, new EditPostRequest("replace", webp));
        Assert.True((await Json<PostResponse>(alice, "PATCH", path, 200, new WritePostRequest("new caption"))).HasImage);
        Assert.Equal(png, await alice.GetByteArrayAsync(Api + path + "/image"));
        Assert.True((await Json<PostResponse>(alice, "PATCH", path, 200, new EditPostRequest("replace", webp))).HasImage);
        using (var image = await Send(bob, "GET", path + "/image", 200))
        {
            Assert.Equal("image/webp", image.Content.Headers.ContentType!.MediaType);
            Assert.Equal(webp, await image.Content.ReadAsByteArrayAsync());
        }
        await Expect(bob, "PUT", $"/users/{owner.Id}/block", 204);
        await Expect(bob, "GET", path + "/image", 404);
        await Expect(bob, "DELETE", $"/users/{owner.Id}/block", 204);
        Assert.False((await Json<PostResponse>(alice, "PATCH", path, 200, new EditPostRequest("remove", RemoveImage: true))).HasImage);
        await Expect(alice, "GET", path + "/image", 404);
        await Expect(alice, "PATCH", path, 200, new EditPostRequest("restore", png));
        await InDb(db => db.Posts.Where(item => item.Id == post.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.IsHidden, true)));
        await Expect(bob, "GET", path + "/image", 404);
    }

    [Fact]
    public async Task Feed_and_detail_filter_counts_and_current_viewer_state_in_sql()
    {
        var (account, alice, _) = await Register("counts_alice");
        var (blocked, bob, _) = await Register("counts_bob");
        var (_, carol, _) = await Register("counts_carol");
        var post = await Post(alice);
        var path = $"/posts/{post.Id}";
        await Expect(bob, "PUT", path + "/like", 204);
        await Expect(carol, "PUT", path + "/like", 204);
        await Expect(bob, "POST", path + "/comments", 201, new { content = "hidden" });
        await Expect(carol, "POST", path + "/comments", 201, new { content = "visible" });
        await Expect(alice, "PUT", path + "/like", 204);
        await Expect(alice, "PUT", path + "/bookmark", 204);
        await Expect(alice, "PUT", $"/users/{blocked.Id}/block", 204);
        var detail = await Json<JsonElement>(alice, "GET", path, 200);
        Assert.Equal(account.Id, detail.GetProperty("author").GetProperty("id").GetGuid());
        Assert.Equal(2, detail.GetProperty("likeCount").GetInt32());
        Assert.Equal(1, detail.GetProperty("commentCount").GetInt32());
        Assert.True(detail.GetProperty("isLikedByMe").GetBoolean());
        Assert.True(detail.GetProperty("isBookmarkedByMe").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, detail.GetProperty("bookmarkedAt").ValueKind);
        Assert.False(detail.GetProperty("isPinned").GetBoolean());
        Assert.Equal(JsonValueKind.Null, detail.GetProperty("updatedAt").ValueKind);
        var before = commandCounter.Count;
        var single = Assert.Single((await Json<PostPageResponse>(alice, "GET", "/feed", 200)).Items);
        var oneItem = commandCounter.Count - before;
        Assert.Equal(2, single.LikeCount);
        Assert.Equal(1, single.CommentCount);
        Assert.Equal(2, oneItem);
        for (var index = 0; index < 19; index++)
            await Post(alice, $"additional {index}");
        before = commandCounter.Count;
        Assert.Equal(20, (await Json<PostPageResponse>(alice, "GET", "/feed?limit=20", 200)).Items.Count);
        Assert.Equal(oneItem, commandCounter.Count - before);
    }

    private sealed class CommandCounter : DbCommandInterceptor
    {
        private int count;
        public int Count => Volatile.Read(ref count);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref count);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    [Fact]
    public async Task Concurrent_pins_leave_one_pin_and_hidden_target_preserves_it()
    {
        var (account, alice, _) = await Register("pin_alice");
        var (_, bob, _) = await Register("pin_bob");
        var first = await Post(alice);
        var second = await Post(alice);
        var hidden = await Post(alice);
        await InDb(db => db.Posts.Where(post => post.Id == hidden.Id).ExecuteUpdateAsync(update => update.SetProperty(post => post.IsHidden, true)));
        await Task.WhenAll(Expect(alice, "PUT", "/users/me/pinned-post", 204, new PinPostRequest(first.Id)),
            Expect(alice, "PUT", "/users/me/pinned-post", 204, new PinPostRequest(second.Id)));
        var pinned = (await Json<ProfileResponse>(bob, "GET", $"/users/{account.Id}", 200)).PinnedPostId;
        Assert.Contains(pinned!.Value, new[] { first.Id, second.Id });
        await Expect(alice, "PUT", "/users/me/pinned-post", 404, new PinPostRequest(hidden.Id));
        Assert.Equal(pinned, (await Json<ProfileResponse>(bob, "GET", $"/users/{account.Id}", 200)).PinnedPostId);
        Assert.Equal(1, await InDb(db => db.Posts.CountAsync(post => post.IsPinned)));
    }

    [Fact]
    public async Task Bookmark_order_is_save_order_and_hidden_bookmarks_can_be_removed()
    {
        var (owner, bob, _) = await Register("save_bob");
        var (_, alice, _) = await Register("save_alice");
        var older = await Post(bob);
        var newer = await Post(bob);
        await Expect(alice, "PUT", $"/posts/{newer.Id}/bookmark", 204);
        await Expect(alice, "PUT", $"/posts/{older.Id}/bookmark", 204);
        var page = await Json<BookmarkPageResponse>(alice, "GET", "/users/me/bookmarks", 200);
        Assert.Equal(new[] { older.Id, newer.Id }, page.Items.Select(item => item.Post.Id));
        var raw = await Json<JsonElement>(alice, "GET", "/users/me/bookmarks", 200);
        var entry = raw.GetProperty("items")[0];
        Assert.Equal(older.Id, entry.GetProperty("post").GetProperty("id").GetGuid());
        Assert.Equal(entry.GetProperty("post").GetProperty("bookmarkedAt").GetDateTimeOffset(), entry.GetProperty("savedAt").GetDateTimeOffset());
        await Expect(alice, "PUT", $"/users/{owner.Id}/block", 204);
        await Expect(alice, "DELETE", $"/posts/{older.Id}/bookmark", 204);
        await Expect(alice, "DELETE", $"/posts/{older.Id}/bookmark", 204);
        Assert.Equal(newer.Id, (await InDb(db => db.Bookmarks.SingleAsync())).PostId);
        await Expect(bob, "DELETE", $"/posts/{newer.Id}", 204);
        await Expect(alice, "DELETE", $"/posts/{newer.Id}/bookmark", 204);
        Assert.Empty(await InDb(db => db.Bookmarks.ToListAsync()));
    }

    [Fact]
    public async Task Post_crud_enforces_validation_ownership_and_cascade_delete()
    {
        var (account, alice, _) = await Register("alice");
        var (_, bob, _) = await Register("bob");
        foreach (var invalid in new[] { "", " ", "null\0character", new string('x', 3001) })
            await Expect(alice, "POST", "/posts", 400, new WritePostRequest(invalid));
        using var created = await Send(alice, "POST", "/posts", 201, new WritePostRequest("  content  "));
        var post = (await created.Content.ReadFromJsonAsync<PostResponse>())!;
        Assert.EndsWith($"/api/v1/posts/{post.Id}", created.Headers.Location!.ToString(), StringComparison.Ordinal);
        Assert.Equal("content", post.Content);
        Assert.Equal(account.Id, post.Author.Id);
        Assert.Null(post.UpdatedAt);
        var path = $"/posts/{post.Id}";
        await Expect(bob, "PATCH", path, 403, new WritePostRequest("forbidden"));
        await Expect(bob, "DELETE", path, 403);
        await Expect(alice, "PATCH", path, 400, new WritePostRequest(" "));
        var updated = await Json<PostResponse>(alice, "PATCH", path, 200, new WritePostRequest(new string('x', 3000)));
        Assert.Equal(3000, updated.Content.Length);
        Assert.NotNull(updated.UpdatedAt);
        Assert.Equal(post.CreatedAt, updated.CreatedAt);
        Assert.Equal(updated.Content, (await Json<PostResponse>(bob, "GET", path, 200)).Content);
        await Expect(bob, "PUT", path + "/like", 204);
        await Expect(bob, "PUT", path + "/bookmark", 204);
        await Expect(bob, "POST", path + "/comments", 201, new { content = "comment" });
        await Expect(alice, "DELETE", path, 204);
        await Expect(alice, "GET", path, 404);
        await Expect(alice, "DELETE", path, 404);
        await Expect(bob, "PUT", path + "/like", 404);
        await InDb(async db =>
        {
            Assert.Empty(await db.Posts.ToListAsync());
            Assert.Empty(await db.PostLikes.ToListAsync());
            Assert.Empty(await db.Bookmarks.ToListAsync());
            Assert.Empty(await db.Comments.ToListAsync());
            Assert.Empty(await db.Notifications.ToListAsync());
        });
    }

    [Fact]
    public async Task Feed_and_profile_cursor_use_timestamp_and_id_and_filter_visibility()
    {
        var (a, alice, _) = await Register("alice");
        var (b, bob, _) = await Register("bob");
        var (_, carol, _) = await Register("carol");
        var first = await Post(alice);
        var second = await Post(alice);
        var third = await Post(bob);
        var hidden = await Post(bob);
        await Post(carol);
        Assert.Equal(2, (await Json<PostPageResponse>(alice, "GET", "/feed", 200)).Items.Count);
        await Expect(alice, "PUT", $"/users/{b.Id}/follow", 204);
        await InDb(async db =>
        {
            await db.Posts.ExecuteUpdateAsync(update => update.SetProperty(post => post.CreatedAt, DateTimeOffset.UnixEpoch));
            await db.Posts.Where(post => post.Id == hidden.Id).ExecuteUpdateAsync(update => update.SetProperty(post => post.IsHidden, true));
        });
        var expected = new[] { first.Id, second.Id, third.Id }.OrderByDescending(id => id.ToString()).ToArray();
        var actual = new List<Guid>();
        string? cursor = null;
        do
        {
            var page = await Json<PostPageResponse>(alice, "GET", "/feed?limit=1" + (cursor is null ? "" : $"&cursor={cursor}"), 200);
            actual.Add(Assert.Single(page.Items).Id);
            cursor = page.NextCursor;
            Assert.True(actual.Count <= expected.Length);
        } while (cursor is not null);
        Assert.Equal(expected, actual);
        Assert.Equal(third.Id, Assert.Single((await Json<PostPageResponse>(alice, "GET", $"/users/{b.Id}/posts", 200)).Items).Id);
        var page1 = await Json<PostPageResponse>(bob, "GET", $"/users/{a.Id}/posts?limit=1", 200);
        var page2 = await Json<PostPageResponse>(bob, "GET", $"/users/{a.Id}/posts?limit=1&cursor={page1.NextCursor}", 200);
        Assert.Equal(new[] { first.Id, second.Id }.OrderByDescending(id => id.ToString()), page1.Items.Concat(page2.Items).Select(post => post.Id));
        Assert.Null(page2.NextCursor);
        await Expect(alice, "GET", "/feed?cursor=invalid", 400);
        await Expect(alice, "GET", "/feed?limit=101", 400);
        await Expect(alice, "GET", $"/users/{Guid.NewGuid()}/posts", 404);
        await Expect(alice, "GET", $"/posts/{hidden.Id}", 404);
        await Expect(alice, "DELETE", $"/users/{b.Id}/follow", 204);
        Assert.Equal(2, (await Json<PostPageResponse>(alice, "GET", "/feed", 200)).Items.Count);
    }

    [Fact]
    public async Task Concurrent_likes_are_idempotent_and_lists_show_viewer_state()
    {
        var (a, alice, _) = await Register("alice");
        var (b, bob, _) = await Register("bob");
        var post = await Post(alice);
        var path = $"/posts/{post.Id}";
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Expect(bob, "PUT", path + "/like", 204)));
        var owner = await Json<PostResponse>(alice, "GET", path, 200);
        var liked = await Json<PostResponse>(bob, "GET", path, 200);
        Assert.Equal(1, owner.LikeCount);
        Assert.False(owner.IsLikedByMe);
        Assert.True(liked.IsLikedByMe);
        Assert.Equal(b.Id, Assert.Single((await Json<PageResponse<UserSummaryResponse>>(alice, "GET", path + "/likes", 200)).Items).Id);
        Assert.Equal(1, await InDb(db => db.PostLikes.CountAsync()));
        Assert.Equal(1, await InDb(db => db.Notifications.CountAsync(item => item.RecipientId == a.Id)));
        await Expect(alice, "PUT", path + "/like", 204);
        Assert.Equal(1, await InDb(db => db.Notifications.CountAsync()));
        await Expect(bob, "DELETE", path + "/like", 204);
        await Expect(bob, "DELETE", path + "/like", 204);
        Assert.False((await Json<PostResponse>(bob, "GET", path, 200)).IsLikedByMe);
        await Expect(alice, "GET", path + "/likes?pageSize=0", 400);
        await Expect(alice, "GET", $"/posts/{Guid.NewGuid()}/likes", 404);
    }

    [Fact]
    public async Task Bookmarks_are_private_idempotent_and_paginated_by_save_time()
    {
        var (_, alice, _) = await Register("alice");
        var (_, bob, _) = await Register("bob");
        var first = await Post(bob);
        var second = await Post(bob);
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Expect(alice, "PUT", $"/posts/{first.Id}/bookmark", 204)));
        await Expect(alice, "PUT", $"/posts/{second.Id}/bookmark", 204);
        Assert.Equal(2, await InDb(db => db.Bookmarks.CountAsync()));
        Assert.True((await Json<PostResponse>(alice, "GET", $"/posts/{first.Id}", 200)).IsBookmarkedByMe);
        Assert.Empty((await Json<BookmarkPageResponse>(bob, "GET", "/users/me/bookmarks", 200)).Items);
        var page1 = await Json<BookmarkPageResponse>(alice, "GET", "/users/me/bookmarks?limit=1", 200);
        Assert.Equal(second.Id, Assert.Single(page1.Items).Post.Id);
        var page2 = await Json<BookmarkPageResponse>(alice, "GET", $"/users/me/bookmarks?limit=1&cursor={page1.NextCursor}", 200);
        Assert.Equal(first.Id, Assert.Single(page2.Items).Post.Id);
        Assert.Null(page2.NextCursor);
        await Expect(alice, "DELETE", $"/posts/{first.Id}/bookmark", 204);
        await Expect(alice, "DELETE", $"/posts/{first.Id}/bookmark", 204);
        Assert.Equal(1, await InDb(db => db.Bookmarks.CountAsync()));
        await Expect(alice, "PUT", $"/posts/{Guid.NewGuid()}/bookmark", 404);
        await Expect(alice, "GET", "/users/me/bookmarks?cursor=invalid", 400);
    }

    [Fact]
    public async Task Search_is_case_insensitive_and_pin_failure_preserves_existing_pin()
    {
        var (a, alice, _) = await Register("alice");
        var (_, bob, _) = await Register("bob");
        var first = await Post(alice, "A searchable post");
        var second = await Post(alice, "Another SEARCHABLE post");
        var foreign = await Post(bob, "Different text");
        await Expect(alice, "PUT", "/users/me/pinned-post", 204, new PinPostRequest(first.Id));
        await Expect(alice, "PUT", "/users/me/pinned-post", 403, new PinPostRequest(foreign.Id));
        Assert.Equal(first.Id, (await Json<ProfileResponse>(bob, "GET", $"/users/{a.Id}", 200)).PinnedPostId);
        await Expect(alice, "PUT", "/users/me/pinned-post", 204, new PinPostRequest(second.Id));
        Assert.Equal(second.Id, (await Json<ProfileResponse>(bob, "GET", $"/users/{a.Id}", 200)).PinnedPostId);
        Assert.Equal(1, await InDb(db => db.Posts.CountAsync(post => post.IsPinned)));
        var page1 = await Json<PostPageResponse>(bob, "GET", "/posts/search?query=SEARCHABLE&limit=1", 200);
        var page2 = await Json<PostPageResponse>(bob, "GET", $"/posts/search?query=searchable&limit=1&cursor={page1.NextCursor}", 200);
        Assert.Equal(new[] { second.Id, first.Id }, page1.Items.Concat(page2.Items).Select(post => post.Id));
        Assert.Null(page2.NextCursor);
        await Expect(alice, "GET", "/posts/search?query=%20", 400);
        await Expect(alice, "PUT", "/users/me/pinned-post", 204, new PinPostRequest(null));
        Assert.Null((await Json<ProfileResponse>(bob, "GET", $"/users/{a.Id}", 200)).PinnedPostId);
    }
}
