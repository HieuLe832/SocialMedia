using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SocialMedia.Tests.Integration;

public sealed class ContractTests : ApiTest
{
    [Fact]
    public async Task OpenApi_documents_all_routes_and_protected_operations_reject_anonymous_requests()
    {
        var expected = new Dictionary<string, string>
        {
            ["/system/concurrency"] = "post",
            ["/auth/register"] = "post", ["/auth/login"] = "post", ["/auth/refresh"] = "post", ["/auth/logout"] = "post",
            ["/auth/sessions"] = "get", ["/auth/sessions/{id}"] = "delete", ["/auth/password"] = "put",
            ["/users/me"] = "get patch", ["/users/{id}"] = "get", ["/users"] = "get", ["/users/me/avatar"] = "put", ["/users/me/avatar/skin"] = "put",
            ["/posts"] = "post", ["/feed"] = "get", ["/posts/{id}"] = "get patch delete", ["/posts/{id}/image"] = "get", ["/users/{id}/posts"] = "get",
            ["/posts/{id}/like"] = "put delete", ["/posts/{id}/likes"] = "get",
            ["/posts/{id}/comments"] = "get post", ["/comments/{id}"] = "patch delete",
            ["/posts/{id}/bookmark"] = "put delete", ["/users/me/bookmarks"] = "get",
            ["/users/{id}/follow"] = "put delete", ["/users/{id}/followers"] = "get", ["/users/{id}/following"] = "get",
            ["/users/{id}/block"] = "put delete", ["/users/me/blocks"] = "get", ["/users/suggestions"] = "get",
            ["/notifications"] = "get", ["/notifications/{id}/read"] = "patch", ["/notifications/read-all"] = "post", ["/notifications/{id}"] = "delete",
            ["/reports"] = "post", ["/moderation/reports"] = "get", ["/moderation/reports/{id}"] = "patch",
            ["/users/me/pinned-post"] = "put", ["/posts/search"] = "get", ["/conversations"] = "get post",
            ["/conversations/{id}/messages"] = "get post", ["/conversations/{id}/read"] = "patch"
        };
        var anonymous = new HashSet<string> { "/auth/register", "/auth/login", "/auth/refresh", "/auth/logout", "/system/concurrency" };
        var verbs = new HashSet<string> { "get", "post", "put", "patch", "delete" };
        var client = Client();
        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var paths = document.RootElement.GetProperty("paths");
        Assert.False(paths.TryGetProperty("/api/system/activity", out _));
        Assert.False(paths.TryGetProperty("/api/system/activity/negotiate", out _));
        Assert.Equal("bearer", document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer").GetProperty("scheme").GetString());
        var actualRoutes = paths.EnumerateObject().SelectMany(path => path.Value.EnumerateObject().Where(operation => verbs.Contains(operation.Name)).Select(operation => (path.Name, operation.Name))).ToHashSet();
        var expectedRoutes = expected.SelectMany(path => path.Value.Split(' ').Select(method => (Api + path.Key, method))).ToHashSet();
        Assert.Equal(53, actualRoutes.Count);
        Assert.Equal(expectedRoutes.Order(), actualRoutes.Order());
        Assert.Equal(5, actualRoutes.Count(route => anonymous.Contains(route.Item1[Api.Length..])));
        foreach (var (path, methods) in expected)
        {
            foreach (var method in methods.Split(' '))
            {
                var operation = paths.GetProperty(Api + path).GetProperty(method);
                Assert.True(operation.GetProperty("responses").GetProperty("429").GetProperty("headers").TryGetProperty("Retry-After", out _));
                foreach (var response in operation.GetProperty("responses").EnumerateObject())
                    Assert.True(response.Value.GetProperty("headers").TryGetProperty("X-Trace-Id", out _));
                if (anonymous.Contains(path))
                {
                    Assert.False(operation.TryGetProperty("security", out var security) && security.GetArrayLength() > 0);
                    continue;
                }
                Assert.True(operation.GetProperty("security")[0].TryGetProperty("Bearer", out _));
                await Expect(client, method.ToUpperInvariant(), path.Replace("{id}", Guid.NewGuid().ToString()), 401);
            }
        }

        foreach (var path in new[] { "/auth/refresh", "/auth/logout" })
        {
            var parameters = paths.GetProperty(Api + path).GetProperty("post").GetProperty("parameters");
            var csrf = Assert.Single(parameters.EnumerateArray(), parameter =>
                parameter.GetProperty("name").GetString() == "X-CSRF-Protection");
            Assert.Equal("header", csrf.GetProperty("in").GetString());
            Assert.True(csrf.GetProperty("required").GetBoolean());
            Assert.Equal("string", csrf.GetProperty("schema").GetProperty("type").GetString());
        }

        var openResponses = paths.GetProperty(Api + "/conversations").GetProperty("post").GetProperty("responses");
        foreach (var status in new[] { "200", "201" })
            Assert.Equal("#/components/schemas/ConversationResponse", openResponses.GetProperty(status)
                .GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString());
    }

    [Fact]
    public async Task Outbox_upgrade_preserves_existing_notifications_without_replaying_them()
    {
        var author = await Register("existing_author");
        var actor = await Register("existing_actor");
        await Expect(actor.Http, "PUT", $"/users/{author.Account.Id}/follow", 204);
        await InDb(async db =>
        {
            var id = await db.Notifications.Select(n => n.Id).SingleAsync();
            await db.Database.MigrateAsync("20261225051630_AddUserLastSeenAt");
            await db.Database.MigrateAsync();
            var existing = await db.Notifications.SingleAsync();
            Assert.Equal(id, existing.Id);
            Assert.False(existing.PendingDelivery);
        });
    }

    [Fact]
    public async Task Migrating_an_existing_database_preserves_data_and_history()
    {
        var (account, _, _) = await Register("migration_existing");
        await InDb(async db =>
        {
            var before = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
            await db.Database.MigrateAsync();
            Assert.Equal(before, await db.Database.GetAppliedMigrationsAsync());
            Assert.True(await db.Users.AnyAsync(user => user.Id == account.Id));
            Assert.False(db.Database.HasPendingModelChanges());
        });
    }

    [Fact]
    public async Task A_fresh_postgres_database_applies_every_migration_and_matches_model()
    {
        await InDb(async db =>
        {
            string[] originalMigrations =
            [
                "20261223140729_InitialIdentity",
                "20261223144338_PostsFeedAndLikes",
                "20261223145827_EngagementAndSocialGraph",
                "20261223151402_SafetyAndMessaging"
            ];
            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
            Assert.Equal(originalMigrations, applied.Take(originalMigrations.Length));
            Assert.Equal(db.Database.GetMigrations(), applied);
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.False(db.Database.HasPendingModelChanges());
        });
    }
}
