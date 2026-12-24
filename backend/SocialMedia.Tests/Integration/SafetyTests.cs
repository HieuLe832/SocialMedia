using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Features.Comments;
using SocialMedia.Api.Features.Auth;
using SocialMedia.Api.Features.Messages;
using SocialMedia.Api.Features.Moderation;
using SocialMedia.Application.Auth;
using Microsoft.Extensions.DependencyInjection;
using SocialMedia.Api.Features.Notifications;
using SocialMedia.Api.Features.Posts;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Tests.Integration;

public sealed class SafetyTests : ApiTest
{
    private async Task GrantModeratorAsync(string username)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IModeratorProvisioning>().GrantAsync(username);
    }

    [Fact]
    public async Task Blocking_hides_both_directions_removes_follows_and_preserves_private_block_list()
    {
        var (a, alice, _) = await Register("alice");
        var (b, bob, _) = await Register("bob");
        var post = await Post(bob, "visible marker");
        var own = await Post(alice);
        await Expect(alice, "PUT", $"/users/{b.Id}/follow", 204);
        await Expect(bob, "PUT", $"/users/{a.Id}/follow", 204);
        await Expect(alice, "PUT", $"/posts/{post.Id}/bookmark", 204);
        await Expect(bob, "POST", $"/posts/{own.Id}/comments", 201, new CreateCommentRequest("comment", null));
        await Expect(bob, "PUT", $"/posts/{own.Id}/like", 204);
        var conversation = await Json<ConversationResponse>(alice, "POST", "/conversations", 201, new OpenConversationRequest(b.Id));
        await Expect(alice, "PUT", $"/users/{a.Id}/block", 400);
        await Expect(alice, "DELETE", $"/users/{a.Id}/block", 400);
        await Expect(alice, "PUT", $"/users/{Guid.NewGuid()}/block", 404);
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Expect(alice, "PUT", $"/users/{b.Id}/block", 204)));
        Assert.Equal(1, await InDb(db => db.Blocks.CountAsync()));
        Assert.Equal(0, await InDb(db => db.Follows.CountAsync()));
        Assert.Equal(b.Id, Assert.Single((await Json<PageResponse<UserSummaryResponse>>(alice, "GET", "/users/me/blocks", 200)).Items).Id);
        Assert.Empty((await Json<PageResponse<UserSummaryResponse>>(bob, "GET", "/users/me/blocks", 200)).Items);
        await Expect(alice, "GET", $"/users/{b.Id}", 404);
        await Expect(bob, "GET", $"/users/{a.Id}", 404);
        await Expect(alice, "GET", $"/users/{b.Id}/posts", 404);
        await Expect(alice, "PUT", $"/users/{b.Id}/follow", 404);
        await Expect(bob, "PUT", $"/users/{a.Id}/follow", 404);
        await Expect(alice, "GET", $"/posts/{post.Id}", 404);
        await Expect(alice, "PUT", $"/posts/{post.Id}/like", 404);
        await Expect(alice, "POST", $"/posts/{post.Id}/comments", 404, new CreateCommentRequest("blocked", null));
        Assert.Empty((await Json<PageResponse<ProfileResponse>>(alice, "GET", "/users?query=bob", 200)).Items);
        Assert.Empty((await Json<PostPageResponse>(alice, "GET", "/posts/search?query=marker", 200)).Items);
        Assert.Empty((await Json<BookmarkPageResponse>(alice, "GET", "/users/me/bookmarks", 200)).Items);
        Assert.Empty((await Json<CommentPageResponse>(alice, "GET", $"/posts/{own.Id}/comments", 200)).Items);
        Assert.Empty((await Json<PageResponse<UserSummaryResponse>>(alice, "GET", $"/posts/{own.Id}/likes", 200)).Items);
        Assert.Equal(0, (await Json<NotificationPageResponse>(alice, "GET", "/notifications", 200)).UnreadCount);
        Assert.Empty((await Json<ConversationPageResponse>(bob, "GET", "/conversations", 200)).Items);
        await Expect(bob, "POST", $"/conversations/{conversation.Id}/messages", 404, new SendMessageRequest("blocked"));
        await Expect(bob, "PUT", $"/users/{a.Id}/block", 204);
        await Expect(alice, "DELETE", $"/users/{b.Id}/block", 204);
        await Expect(alice, "GET", $"/users/{b.Id}", 404);
        await Expect(bob, "DELETE", $"/users/{a.Id}/block", 204);
        await Expect(bob, "DELETE", $"/users/{a.Id}/block", 204);
        Assert.False((await Json<ProfileResponse>(alice, "GET", $"/users/{b.Id}", 200)).IsFollowedByMe);
        Assert.Equal(post.Id, Assert.Single((await Json<BookmarkPageResponse>(alice, "GET", "/users/me/bookmarks", 200)).Items).Post.Id);
    }

    [Fact]
    public async Task Concurrent_follow_and_block_never_leave_a_follow_across_the_block()
    {
        var (a, alice, _) = await Register("race_alice");
        var (b, bob, _) = await Register("race_bob");
        await Expect(bob, "PUT", $"/users/{a.Id}/follow", 204);
        var requests = await Task.WhenAll(alice.PutAsync(Api + $"/users/{b.Id}/follow", null), bob.PutAsync(Api + $"/users/{a.Id}/block", null));
        try
        {
            Assert.Contains((int)requests[0].StatusCode, new[] { 204, 404 });
            Assert.Equal(204, (int)requests[1].StatusCode);
            Assert.True(await InDb(db => db.Blocks.AnyAsync(block => block.BlockerId == b.Id && block.BlockedId == a.Id)));
            Assert.Empty(await InDb(db => db.Follows.ToListAsync()));
        }
        finally
        {
            foreach (var request in requests) request.Dispose();
        }
    }

    [Fact]
    public async Task Concurrent_report_creation_and_resolution_each_have_one_winner()
    {
        var (_, alice, _) = await Register("race_reporter");
        var (_, bob, _) = await Register("race_author");
        var moderator = await Moderator();
        await Register("moderator2");
        await GrantModeratorAsync("moderator2");
        var auth = await Json<AuthResponse>(Client(), "POST", "/auth/login", 200, new LoginRequest("moderator2", Password));
        var otherModerator = Client(auth.AccessToken);
        var post = await Post(bob);
        var request = new CreateReportRequest("Post", post.Id, "concurrent reason");
        var creates = await Task.WhenAll(alice.PostAsJsonAsync(Api + "/reports", request), alice.PostAsJsonAsync(Api + "/reports", request));
        Guid reportId;
        try
        {
            Assert.Equal(new[] { 201, 409 }, creates.Select(response => (int)response.StatusCode).Order());
            reportId = (await creates.Single(response => response.IsSuccessStatusCode).Content.ReadFromJsonAsync<ReportResponse>())!.Id;
        }
        finally
        {
            foreach (var response in creates) response.Dispose();
        }
        var body = new ResolveReportRequest(" HIDE ", "concurrent resolution");
        var path = Api + $"/moderation/reports/{reportId}";
        var resolves = await Task.WhenAll(moderator.PatchAsJsonAsync(path, body), otherModerator.PatchAsJsonAsync(path, body));
        try
        {
            Assert.Equal(new[] { 200, 409 }, resolves.Select(response => (int)response.StatusCode).Order());
            var report = (await resolves.Single(response => response.IsSuccessStatusCode).Content.ReadFromJsonAsync<ReportResponse>())!;
            Assert.Equal("Resolved", report.Status);
            Assert.Equal("hide", report.Decision);
            Assert.NotNull(report.ResolvedById);
            Assert.Equal(report.ResolvedById, (await InDb(db => db.Reports.SingleAsync())).ResolvedById);
            Assert.True(await InDb(db => db.Posts.Where(item => item.Id == post.Id).Select(item => item.IsHidden).SingleAsync()));
            await Expect(alice, "GET", $"/posts/{post.Id}", 404);
        }
        finally
        {
            foreach (var response in resolves) response.Dispose();
        }
    }

    private async Task<HttpClient> Moderator()
    {
        var (_, regular, _) = await Register("moderator");
        await GrantModeratorAsync("moderator");
        await GrantModeratorAsync("moderator");
        await Expect(regular, "GET", "/moderation/reports", 403);
        var auth = await Json<AuthResponse>(Client(), "POST", "/auth/login", 200, new LoginRequest("moderator", Password));
        return Client(auth.AccessToken);
    }

    [Fact]
    public async Task Moderation_filters_reports_hides_content_deactivates_users_and_dismisses_reports()
    {
        var (a, alice, _) = await Register("alice");
        var (b, bob, _) = await Register("bob");
        var (c, carol, _) = await Register("carol");
        var moderator = await Moderator();
        var post = await Post(bob, "reported text");
        var aPost = await Post(alice);
        var comment = await Json<CommentResponse>(bob, "POST", $"/posts/{aPost.Id}/comments", 201, new CreateCommentRequest("reported comment", null));
        await Expect(alice, "POST", "/reports", 400, new CreateReportRequest("Invalid", post.Id, "reason"));
        await Expect(alice, "POST", "/reports", 400, new CreateReportRequest("User", a.Id, "self"));
        await Expect(alice, "POST", "/reports", 404, new CreateReportRequest("Post", Guid.NewGuid(), "missing"));
        var report = await Json<ReportResponse>(alice, "POST", "/reports", 201, new CreateReportRequest("Post", post.Id, " reason "));
        Assert.Equal("reported text", report.TargetPreview);
        Assert.Equal("reason", report.Reason);
        await Expect(alice, "POST", "/reports", 409, new CreateReportRequest("Post", post.Id, "duplicate"));
        var commentReport = await Json<ReportResponse>(alice, "POST", "/reports", 201, new CreateReportRequest("Comment", comment.Id, "reason"));
        var userReport = await Json<ReportResponse>(alice, "POST", "/reports", 201, new CreateReportRequest("User", c.Id, "reason"));
        var dismissed = await Json<ReportResponse>(bob, "POST", "/reports", 201, new CreateReportRequest("Post", aPost.Id, "reason"));
        await Expect(alice, "GET", "/moderation/reports", 403);
        await Expect(alice, "PATCH", $"/moderation/reports/{report.Id}", 403, new ResolveReportRequest("hide", "notes"));
        var queue = await Json<PageResponse<ReportResponse>>(moderator, "GET", "/moderation/reports?status=pending&pageSize=2", 200);
        Assert.Equal(2, queue.Items.Count);
        Assert.True(queue.HasMore);
        await Expect(moderator, "GET", "/moderation/reports?status=invalid", 400);
        await Expect(moderator, "PATCH", $"/moderation/reports/{userReport.Id}", 400, new ResolveReportRequest("hide", "invalid"));
        await Expect(bob, "PUT", "/users/me/pinned-post", 204, new PinPostRequest(post.Id));
        await Expect(alice, "PUT", $"/posts/{post.Id}/bookmark", 204);
        foreach (var (id, decision, status) in new[] { (report.Id, "hide", "Resolved"), (commentReport.Id, "hide", "Resolved"), (userReport.Id, "deactivate", "Resolved"), (dismissed.Id, "dismiss", "Dismissed") })
        {
            var resolved = await Json<ReportResponse>(moderator, "PATCH", $"/moderation/reports/{id}", 200, new ResolveReportRequest(decision, "notes"));
            Assert.Equal(status, resolved.Status);
            Assert.NotNull(resolved.ResolvedById);
        }
        await Expect(alice, "GET", $"/posts/{post.Id}", 404);
        Assert.Empty((await Json<BookmarkPageResponse>(alice, "GET", "/users/me/bookmarks", 200)).Items);
        Assert.Null((await Json<ProfileResponse>(alice, "GET", $"/users/{b.Id}", 200)).PinnedPostId);
        Assert.Empty((await Json<CommentPageResponse>(alice, "GET", $"/posts/{aPost.Id}/comments", 200)).Items);
        await Expect(carol, "GET", "/users/me", 401);
        await Expect(Client(), "POST", "/auth/login", 401, new LoginRequest("carol", Password));
        Assert.False(await InDb(db => db.Sessions.AnyAsync(session => session.UserId == c.Id && session.RevokedAt == null)));
        await Expect(bob, "GET", $"/posts/{aPost.Id}", 200);
        await Expect(moderator, "PATCH", $"/moderation/reports/{report.Id}", 409, new ResolveReportRequest("hide", "again"));
        Assert.Empty((await Json<PageResponse<ReportResponse>>(moderator, "GET", "/moderation/reports?status=pending", 200)).Items);
        Assert.Equal(3, (await Json<PageResponse<ReportResponse>>(moderator, "GET", "/moderation/reports?status=resolved", 200)).Items.Count);
        Assert.Equal(dismissed.Id, Assert.Single((await Json<PageResponse<ReportResponse>>(moderator, "GET", "/moderation/reports?status=dismissed", 200)).Items).Id);
    }

    [Fact]
    public async Task Failed_moderation_action_rolls_back_report_status()
    {
        var (_, alice, _) = await Register("alice");
        var (_, bob, _) = await Register("bob");
        var moderator = await Moderator();
        var post = await Post(bob);
        var report = await Json<ReportResponse>(alice, "POST", "/reports", 201, new CreateReportRequest("Post", post.Id, "reason"));
        await Expect(bob, "DELETE", $"/posts/{post.Id}", 204);
        await Expect(moderator, "PATCH", $"/moderation/reports/{report.Id}", 404, new ResolveReportRequest("hide", "gone"));
        var pending = Assert.Single((await Json<PageResponse<ReportResponse>>(moderator, "GET", "/moderation/reports?status=pending", 200)).Items);
        Assert.Equal(report.Id, pending.Id);
        Assert.Null(pending.ResolvedById);
        Assert.Equal("Dismissed", (await Json<ReportResponse>(moderator, "PATCH", $"/moderation/reports/{report.Id}", 200, new ResolveReportRequest("dismiss", "gone"))).Status);
    }

    [Fact]
    public async Task Moderator_cannot_deactivate_own_account_through_another_users_report()
    {
        var (_, alice, _) = await Register("alice");
        var moderator = await Moderator();
        var account = await Json<AccountResponse>(moderator, "GET", "/users/me", 200);
        var sessions = await Json<SessionResponse[]>(moderator, "GET", "/auth/sessions", 200);
        var current = Assert.Single(sessions, session => session.IsCurrent);
        var report = await Json<ReportResponse>(alice, "POST", "/reports", 201,
            new CreateReportRequest("User", account.Id, "reason"));

        await Expect(moderator, "PATCH", $"/moderation/reports/{report.Id}", 400,
            new ResolveReportRequest("deactivate", "notes"));

        var pending = Assert.Single((await Json<PageResponse<ReportResponse>>(moderator, "GET", "/moderation/reports?status=pending", 200)).Items);
        Assert.Equal(report.Id, pending.Id);
        Assert.Equal("Pending", pending.Status);
        Assert.Null(pending.ResolvedById);
        Assert.Null(pending.ResolvedAt);
        Assert.Null(pending.Decision);
        Assert.Null(pending.ResolutionNotes);
        Assert.True(await InDb(db => db.Users.Where(user => user.Id == account.Id).Select(user => user.IsActive).SingleAsync()));
        Assert.Null(await InDb(db => db.Sessions.Where(session => session.Id == current.Id)
            .Select(session => session.RevokedAt).SingleAsync()));
        await Expect(moderator, "GET", "/users/me", 200);
    }
}
