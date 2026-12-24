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
            ["/auth/register"] = "post", ["/auth/login"] = "post", ["/auth/refresh"] = "post", ["/auth/logout"] = "post",
            ["/auth/sessions"] = "get", ["/auth/sessions/{id}"] = "delete", ["/auth/password"] = "put",
            ["/users/me"] = "get patch", ["/users/{id}"] = "get", ["/users"] = "get", ["/users/me/avatar"] = "put",
            ["/posts"] = "post", ["/feed"] = "get", ["/posts/{id}"] = "get patch delete", ["/users/{id}/posts"] = "get",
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
        var anonymous = new HashSet<string> { "/auth/register", "/auth/login", "/auth/refresh", "/auth/logout" };
        var verbs = new HashSet<string> { "get", "post", "put", "patch", "delete" };
        var client = Client();
        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var paths = document.RootElement.GetProperty("paths");
        Assert.Equal("bearer", document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer").GetProperty("scheme").GetString());
        var actualRoutes = paths.EnumerateObject().SelectMany(path => path.Value.EnumerateObject().Where(operation => verbs.Contains(operation.Name)).Select(operation => (path.Name, operation.Name))).ToHashSet();
        var expectedRoutes = expected.SelectMany(path => path.Value.Split(' ').Select(method => (Api + path.Key, method))).ToHashSet();
        Assert.Equal(50, actualRoutes.Count);
        Assert.Equal(expectedRoutes.Order(), actualRoutes.Order());
        foreach (var (path, methods) in expected)
        {
            foreach (var method in methods.Split(' '))
            {
                var operation = paths.GetProperty(Api + path).GetProperty(method);
                if (anonymous.Contains(path))
                {
                    Assert.False(operation.TryGetProperty("security", out var security) && security.GetArrayLength() > 0);
                    continue;
                }
                Assert.True(operation.GetProperty("security")[0].TryGetProperty("Bearer", out _));
                await Expect(client, method.ToUpperInvariant(), path.Replace("{id}", Guid.NewGuid().ToString()), 401);
            }
        }
    }

    [Fact]
    public async Task A_fresh_postgres_database_applies_every_migration_and_matches_model()
    {
        await InDb(async db =>
        {
            Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.False(db.Database.HasPendingModelChanges());
        });
    }
}
