using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Features.Comments;
using SocialMedia.Api.Features.Posts;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Features.Notifications;

namespace SocialMedia.Tests.Integration;

public sealed class EngagementTests : ApiTest
{
    [Fact]
    public async Task Comment_threads_validate_parent_ownership_and_preserve_deleted_root_until_last_reply_disappears()
    {
        var (_, alice, _) = await Register("alice");
        var (_, bob, _) = await Register("bob");
        var post = await Post(alice);
        var other = await Post(alice);
        var path = $"/posts/{post.Id}/comments";
        foreach (var invalid in new[] { "", " ", "bad\0text", new string('x', 1001) })
            await Expect(bob, "POST", path, 400, new CreateCommentRequest(invalid, null));
        var root = await Json<CommentResponse>(bob, "POST", path, 201, new CreateCommentRequest("  root  ", null));
        Assert.Equal("root", root.Content);
        var reply = await Json<CommentResponse>(alice, "POST", path, 201, new CreateCommentRequest("reply", root.Id));
        await Expect(alice, "POST", path, 400, new CreateCommentRequest("too deep", reply.Id));
        await Expect(alice, "POST", $"/posts/{other.Id}/comments", 400, new CreateCommentRequest("wrong post", root.Id));
        await Expect(alice, "PATCH", $"/comments/{root.Id}", 403, new UpdateCommentRequest("forbidden"));
        await Expect(alice, "DELETE", $"/comments/{root.Id}", 403);
        var updated = await Json<CommentResponse>(bob, "PATCH", $"/comments/{root.Id}", 200, new UpdateCommentRequest(new string('x', 1000)));
        Assert.Equal(1000, updated.Content!.Length);
        Assert.NotNull(updated.UpdatedAt);
        var roots = await Json<CommentPageResponse>(alice, "GET", path, 200);
        Assert.Equal(1, Assert.Single(roots.Items).ReplyCount);
        Assert.Equal(reply.Id, Assert.Single((await Json<CommentPageResponse>(alice, "GET", $"{path}?parentCommentId={root.Id}", 200)).Items).Id);
        Assert.Equal(2, (await Json<PostResponse>(alice, "GET", $"/posts/{post.Id}", 200)).CommentCount);
        await Expect(bob, "DELETE", $"/comments/{root.Id}", 204);
        var placeholder = Assert.Single((await Json<CommentPageResponse>(alice, "GET", path, 200)).Items);
        Assert.True(placeholder.IsDeleted);
        Assert.Null(placeholder.Content);
        Assert.Equal(1, placeholder.ReplyCount);
        await Expect(bob, "PATCH", $"/comments/{root.Id}", 404, new UpdateCommentRequest("restore"));
        await Expect(alice, "POST", path, 400, new CreateCommentRequest("new reply", root.Id));
        await Expect(alice, "DELETE", $"/comments/{reply.Id}", 204);
        Assert.Empty((await Json<CommentPageResponse>(alice, "GET", path, 200)).Items);
        Assert.Equal(0, (await Json<PostResponse>(alice, "GET", $"/posts/{post.Id}", 200)).CommentCount);
        Assert.Equal(2, await InDb(db => db.Comments.CountAsync(comment => comment.DeletedAt != null && comment.Content == "")));
        Assert.Empty(await InDb(db => db.Notifications.ToListAsync()));
        await Expect(alice, "GET", $"{path}?parentCommentId={Guid.NewGuid()}", 404);
    }

    [Fact]
    public async Task Comment_root_and_reply_pages_have_stable_no_duplicate_cursors()
    {
        var (_, alice, _) = await Register("alice");
        var post = await Post(alice);
        var path = $"/posts/{post.Id}/comments";
        var first = await Json<CommentResponse>(alice, "POST", path, 201, new CreateCommentRequest("first", null));
        var second = await Json<CommentResponse>(alice, "POST", path, 201, new CreateCommentRequest("second", null));
        var reply1 = await Json<CommentResponse>(alice, "POST", path, 201, new CreateCommentRequest("first reply", first.Id));
        var reply2 = await Json<CommentResponse>(alice, "POST", path, 201, new CreateCommentRequest("second reply", first.Id));
        foreach (var (query, expected) in new[] { ("limit=1", new[] { second.Id, first.Id }), ($"limit=1&parentCommentId={first.Id}", new[] { reply2.Id, reply1.Id }) })
        {
            var a = await Json<CommentPageResponse>(alice, "GET", $"{path}?{query}", 200);
            var b = await Json<CommentPageResponse>(alice, "GET", $"{path}?{query}&cursor={a.NextCursor}", 200);
            Assert.Equal(expected, a.Items.Concat(b.Items).Select(comment => comment.Id));
            Assert.Null(b.NextCursor);
        }
        await Expect(alice, "GET", $"{path}?cursor=bad", 400);
        await Expect(alice, "GET", $"{path}?limit=0", 400);
    }

    [Fact]
    public async Task Follow_is_idempotent_lists_are_paginated_and_suggestions_rank_mutual_connections()
    {
        var (a, alice, _) = await Register("alice");
        var (b, bob, _) = await Register("bob");
        var (c, carol, _) = await Register("carol");
        var (d, dave, _) = await Register("dave");
        await Expect(alice, "PUT", $"/users/{a.Id}/follow", 400);
        await Expect(alice, "DELETE", $"/users/{a.Id}/follow", 400);
        await Expect(alice, "PUT", $"/users/{Guid.NewGuid()}/follow", 404);
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Expect(alice, "PUT", $"/users/{b.Id}/follow", 204)));
        await Expect(carol, "PUT", $"/users/{b.Id}/follow", 204);
        await Expect(bob, "PUT", $"/users/{d.Id}/follow", 204);
        Assert.Equal(3, await InDb(db => db.Follows.CountAsync()));
        var profile = await Json<ProfileResponse>(alice, "GET", $"/users/{b.Id}", 200);
        Assert.True(profile.IsFollowedByMe);
        Assert.Equal(2, profile.FollowerCount);
        var page1 = await Json<PageResponse<UserSummaryResponse>>(bob, "GET", $"/users/{b.Id}/followers?pageSize=1", 200);
        var page2 = await Json<PageResponse<UserSummaryResponse>>(bob, "GET", $"/users/{b.Id}/followers?pageSize=1&page=2", 200);
        Assert.True(page1.HasMore);
        Assert.False(page2.HasMore);
        Assert.Equal(new[] { a.Id, c.Id }.Order(), page1.Items.Concat(page2.Items).Select(user => user.Id).Order());
        Assert.Equal(b.Id, Assert.Single((await Json<PageResponse<UserSummaryResponse>>(alice, "GET", $"/users/{a.Id}/following", 200)).Items).Id);
        var suggested = await Json<PageResponse<UserSuggestionResponse>>(alice, "GET", "/users/suggestions?pageSize=1", 200);
        Assert.Equal(d.Id, Assert.Single(suggested.Items).User.Id);
        Assert.Equal(1, suggested.Items[0].MutualFollowCount);
        Assert.True(suggested.HasMore);
        await Expect(alice, "DELETE", $"/users/{b.Id}/follow", 204);
        await Expect(alice, "DELETE", $"/users/{b.Id}/follow", 204);
        Assert.False((await Json<ProfileResponse>(alice, "GET", $"/users/{b.Id}", 200)).IsFollowedByMe);
        await Expect(alice, "GET", $"/users/{b.Id}/followers?pageSize=101", 400);
        await Expect(alice, "GET", "/users/suggestions?page=0", 400);
    }

    [Fact]
    public async Task Notification_inbox_is_private_and_supports_read_all_delete_and_pagination()
    {
        var (a, alice, _) = await Register("alice");
        var (_, bob, _) = await Register("bob");
        var post = await Post(alice);
        await Expect(bob, "PUT", $"/users/{a.Id}/follow", 204);
        await Expect(bob, "PUT", $"/posts/{post.Id}/like", 204);
        await Expect(bob, "POST", $"/posts/{post.Id}/comments", 201, new CreateCommentRequest("hi", null));
        await Expect(alice, "PUT", $"/posts/{post.Id}/like", 204);
        var page1 = await Json<NotificationPageResponse>(alice, "GET", "/notifications?limit=2", 200);
        Assert.Equal(3, page1.UnreadCount);
        var page2 = await Json<NotificationPageResponse>(alice, "GET", $"/notifications?limit=2&cursor={page1.NextCursor}", 200);
        var all = page1.Items.Concat(page2.Items).ToArray();
        Assert.Equal(new[] { "Comment", "Follow", "PostLike" }, all.Select(item => item.Type).Order());
        Assert.Null(page2.NextCursor);
        var id = all[0].Id;
        await Expect(bob, "PATCH", $"/notifications/{id}/read", 404);
        await Expect(bob, "DELETE", $"/notifications/{id}", 404);
        await Expect(alice, "PATCH", $"/notifications/{id}/read", 204);
        var read = await InDb(db => db.Notifications.Where(item => item.Id == id).Select(item => item.ReadAt).SingleAsync());
        Assert.NotNull(read);
        await Expect(alice, "PATCH", $"/notifications/{id}/read", 204);
        Assert.Equal(read, await InDb(db => db.Notifications.Where(item => item.Id == id).Select(item => item.ReadAt).SingleAsync()));
        var unread = await Json<NotificationPageResponse>(alice, "GET", "/notifications?unreadOnly=true", 200);
        Assert.Equal(2, unread.UnreadCount);
        Assert.All(unread.Items, item => Assert.Null(item.ReadAt));
        await Expect(alice, "POST", "/notifications/read-all", 204);
        Assert.Empty((await Json<NotificationPageResponse>(alice, "GET", "/notifications?unreadOnly=true", 200)).Items);
        await Expect(alice, "DELETE", $"/notifications/{id}", 204);
        await Expect(alice, "DELETE", $"/notifications/{id}", 404);
        Assert.Equal(2, await InDb(db => db.Notifications.CountAsync()));
        await Expect(alice, "GET", "/notifications?cursor=invalid", 400);
    }

    [Fact]
    public async Task Notification_cursor_handles_equal_timestamps_and_counts_before_paging()
    {
        var (recipient, alice, _) = await Register("inbox_alice");
        var (_, bob, _) = await Register("inbox_bob");
        var post = await Post(alice);
        await Expect(bob, "PUT", $"/users/{recipient.Id}/follow", 204);
        await Expect(bob, "PUT", $"/posts/{post.Id}/like", 204);
        await InDb(db => db.Notifications.ExecuteUpdateAsync(update => update.SetProperty(item => item.CreatedAt, DateTimeOffset.UnixEpoch)));
        var ids = await InDb(db => db.Notifications.OrderByDescending(item => item.Id).Select(item => item.Id).ToArrayAsync());
        var first = await Json<NotificationPageResponse>(alice, "GET", "/notifications?limit=1", 200);
        Assert.Equal(ids[0], Assert.Single(first.Items).Id);
        Assert.Equal(2, first.UnreadCount);
        var second = await Json<NotificationPageResponse>(alice, "GET", $"/notifications?limit=1&cursor={first.NextCursor}", 200);
        Assert.Equal(ids[1], Assert.Single(second.Items).Id);
        Assert.Equal(2, second.UnreadCount);
        Assert.Null(second.NextCursor);
        await Expect(alice, "POST", "/notifications/read-all", 204);
        var timestamps = await InDb(db => db.Notifications.OrderBy(item => item.Id).Select(item => item.ReadAt).ToArrayAsync());
        await Expect(alice, "POST", "/notifications/read-all", 204);
        Assert.Equal(timestamps, await InDb(db => db.Notifications.OrderBy(item => item.Id).Select(item => item.ReadAt).ToArrayAsync()));
    }

    [Fact]
    public async Task Notification_service_errors_and_binding_errors_keep_their_raw_problem_details_shape()
    {
        var (a, alice, _) = await Register("alice");
        var (_, bob, _) = await Register("bob");
        await Expect(bob, "PUT", $"/users/{a.Id}/follow", 204);
        var notification = Assert.Single((await Json<NotificationPageResponse>(alice, "GET", "/notifications", 200)).Items);

        using var missing = await Send(bob, "PATCH", $"/notifications/{notification.Id}/read", 404);
        Assert.Equal("application/problem+json", missing.Content.Headers.ContentType?.MediaType);
        using var missingJson = JsonDocument.Parse(await missing.Content.ReadAsStringAsync());
        Assert.Equal(404, missingJson.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Notification not found.", missingJson.RootElement.GetProperty("title").GetString());
        Assert.False(missingJson.RootElement.TryGetProperty("errors", out _));

        using var invalid = await Send(alice, "GET", "/notifications?limit=0", 400);
        Assert.Equal("application/problem+json", invalid.Content.Headers.ContentType?.MediaType);
        using var invalidJson = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync());
        Assert.Equal(400, invalidJson.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("One or more validation errors occurred.", invalidJson.RootElement.GetProperty("title").GetString());
        var error = Assert.Single(invalidJson.RootElement.GetProperty("errors").GetProperty("limit").EnumerateArray());
        Assert.False(string.IsNullOrWhiteSpace(error.GetString()));
    }

    [Fact]
    public async Task Notification_read_operations_only_mark_visible_notifications_after_blocking()
    {
        var (a, alice, _) = await Register("alice");
        var (b, bob, _) = await Register("bob");
        var (c, carol, _) = await Register("carol");
        await Expect(bob, "PUT", $"/users/{a.Id}/follow", 204);
        await Expect(carol, "PUT", $"/users/{a.Id}/follow", 204);
        var inbox = await Json<NotificationPageResponse>(alice, "GET", "/notifications", 200);
        Assert.Equal(2, inbox.UnreadCount);
        var hidden = Assert.Single(inbox.Items, item => item.Actor.Id == b.Id);
        var visible = Assert.Single(inbox.Items, item => item.Actor.Id == c.Id);
        Assert.All(inbox.Items, item => Assert.Null(item.ReadAt));

        await Expect(alice, "PUT", $"/users/{b.Id}/block", 204);
        var filtered = await Json<NotificationPageResponse>(alice, "GET", "/notifications", 200);
        Assert.Equal(1, filtered.UnreadCount);
        Assert.Equal(visible.Id, Assert.Single(filtered.Items).Id);
        await Expect(alice, "POST", "/notifications/read-all", 204);
        await Expect(alice, "PATCH", $"/notifications/{hidden.Id}/read", 404);

        var readTimes = await InDb(db => db.Notifications.Where(item => item.RecipientId == a.Id)
            .ToDictionaryAsync(item => item.Id, item => item.ReadAt));
        Assert.Equal(2, readTimes.Count);
        Assert.Null(readTimes[hidden.Id]);
        Assert.NotNull(readTimes[visible.Id]);
        var unread = await Json<NotificationPageResponse>(alice, "GET", "/notifications?unreadOnly=true", 200);
        Assert.Equal(0, unread.UnreadCount);
        Assert.Empty(unread.Items);
    }

    [Fact]
    public async Task Notification_recipient_can_delete_a_hidden_notification_by_id()
    {
        var (a, alice, _) = await Register("alice");
        var (b, bob, _) = await Register("bob");
        await Expect(bob, "PUT", $"/users/{a.Id}/follow", 204);
        var hidden = Assert.Single((await Json<NotificationPageResponse>(alice, "GET", "/notifications", 200)).Items);

        await Expect(alice, "PUT", $"/users/{b.Id}/block", 204);
        Assert.Empty((await Json<NotificationPageResponse>(alice, "GET", "/notifications", 200)).Items);
        await Expect(bob, "DELETE", $"/notifications/{hidden.Id}", 404);
        Assert.True(await InDb(db => db.Notifications.AnyAsync(item => item.Id == hidden.Id)));
        await Expect(alice, "DELETE", $"/notifications/{hidden.Id}", 204);
        Assert.False(await InDb(db => db.Notifications.AnyAsync(item => item.Id == hidden.Id)));
    }
}
