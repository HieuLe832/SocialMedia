using SocialMedia.Infrastructure.Identity;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SocialMedia.Application.Auth;
using SocialMedia.Api.Features.Auth;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Tests.Integration;

public sealed class AuthProfileTests : ApiTest
{
    [Fact]
    public async Task Registration_validates_and_rejects_duplicate_normalized_credentials()
    {
        var client = Client();
        var request = Registration("alice");
        foreach (var invalid in new[] { request with { Username = "!" }, request with { Email = "invalid" },
            request with { Password = "password" }, request with { DisplayName = " " } })
            await Expect(client, "POST", "/auth/register", 400, invalid);
        var account = await Json<AccountResponse>(client, "POST", "/auth/register", 201, request);
        await Expect(client, "POST", "/auth/register", 409, request with { Username = "ALICE", Email = "another@example.test" });
        await Expect(client, "POST", "/auth/register", 409, request with { Username = "other", Email = "ALICE@example.test" });
        var persisted = await InDb(db => db.Users.SingleAsync());
        Assert.Equal(account.Id, persisted.Id);
        Assert.NotEqual(Password, persisted.PasswordHash);
        Assert.False(string.IsNullOrEmpty(persisted.PasswordHash));
    }

    [Fact]
    public async Task Login_accepts_email_and_locks_account_after_five_failures()
    {
        var (account, _, _) = await Register("alice");
        var client = Client();
        var auth = await Json<AuthResponse>(client, "POST", "/auth/login", 200, new LoginRequest(" ALICE@example.test ", Password));
        Assert.Equal(account.Id, auth.User.Id);
        await Expect(client, "POST", "/auth/login", 401, new LoginRequest("missing", Password));
        for (var attempt = 1; attempt <= 5; attempt++)
            await Expect(client, "POST", "/auth/login", attempt == 5 ? 429 : 401, new LoginRequest("alice", "wrong"));
        await Expect(client, "POST", "/auth/login", 429, new LoginRequest("alice", Password));
        Assert.NotNull((await InDb(db => db.Users.SingleAsync())).LockoutEnd);
    }

    [Fact]
    public async Task Refresh_is_csrf_protected_and_only_one_concurrent_rotation_succeeds()
    {
        var (account, _, _) = await Register("alice");
        var client = Client(cookies: false);
        using var login = await Send(client, "POST", "/auth/login", 200, new LoginRequest("alice", Password));
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1/auth", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("no-store", login.Headers.CacheControl!.ToString());
        var token = cookie.Split(';')[0].Split('=')[1];
        using var denied = await Send(client, "POST", "/auth/refresh", 403, refreshCookie: token);
        using var deniedLogout = await Send(client, "POST", "/auth/logout", 403, refreshCookie: token);
        var requests = await Task.WhenAll(Enumerable.Range(0, 2).Select(async _ =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, Api + "/auth/refresh");
            request.Headers.Add("Cookie", $"socialmedia_refresh={token}");
            request.Headers.Add("X-CSRF-Protection", "1");
            return await client.SendAsync(request);
        }));
        try
        {
            Assert.Equal(new[] { 200, 401 }, requests.Select(response => (int)response.StatusCode).Order());
            var winner = requests.Single(response => response.IsSuccessStatusCode);
            var rotated = Assert.Single(winner.Headers.GetValues("Set-Cookie")).Split(';')[0].Split('=')[1];
            Assert.NotEqual(token, rotated);
            Assert.True(await InDb(db => db.Sessions.AnyAsync(session => session.UserId == account.Id && session.RefreshTokenHash == TokenService.HashRefreshToken(rotated))));
            Assert.False(await InDb(db => db.Sessions.AnyAsync(session => session.RefreshTokenHash == TokenService.HashRefreshToken(token))));
            using var replay = await Send(client, "POST", "/auth/refresh", 401, refreshCookie: token, csrf: true);
            using var logout = await Send(client, "POST", "/auth/logout", 204, refreshCookie: rotated, csrf: true);
            using var rejected = await Send(client, "POST", "/auth/refresh", 401, refreshCookie: rotated, csrf: true);
            var access = (await winner.Content.ReadFromJsonAsync<AuthResponse>())!.AccessToken;
            await Expect(Client(access), "GET", "/users/me", 401);
        }
        finally
        {
            foreach (var response in requests) response.Dispose();
        }
    }

    [Fact]
    public async Task Sessions_are_private_and_password_change_revokes_all_sessions()
    {
        var (account, alice, _) = await Register("alice");
        var (_, bob, _) = await Register("bob");
        var second = await Json<AuthResponse>(Client(), "POST", "/auth/login", 200, new LoginRequest("alice", Password));
        var sessions = await Json<SessionResponse[]>(alice, "GET", "/auth/sessions", 200);
        Assert.Equal(2, sessions.Length);
        Assert.Single(sessions, session => session.IsCurrent);
        var otherId = sessions.Single(session => !session.IsCurrent).Id;
        await Expect(bob, "DELETE", $"/auth/sessions/{otherId}", 404);
        await Expect(alice, "DELETE", $"/auth/sessions/{otherId}", 204);
        await Expect(Client(second.AccessToken), "GET", "/users/me", 401);
        var third = await Json<AuthResponse>(Client(), "POST", "/auth/login", 200, new LoginRequest("alice", Password));
        await Expect(alice, "PUT", "/auth/password", 400, new ChangePasswordRequest("wrong", "NewPassword123"));
        await Expect(alice, "PUT", "/auth/password", 204, new ChangePasswordRequest(Password, "NewPassword123"));
        await Expect(alice, "GET", "/users/me", 401);
        await Expect(Client(third.AccessToken), "GET", "/users/me", 401);
        Assert.False(await InDb(db => db.Sessions.AnyAsync(session => session.UserId == account.Id && session.RevokedAt == null)));
        await Expect(Client(), "POST", "/auth/login", 401, new LoginRequest("alice", Password));
        await Expect(Client(), "POST", "/auth/login", 200, new LoginRequest("alice", "NewPassword123"));
    }

    [Fact]
    public async Task Password_change_rolls_back_if_session_revocation_fails()
    {
        var (account, alice, _) = await Register("rollback_alice");
        await InDb(db => db.Database.ExecuteSqlRawAsync("""
            CREATE FUNCTION reject_fixture_session_revocation() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF NEW."RevokedAt" IS NOT NULL THEN
                    RAISE EXCEPTION 'fixture session revocation failure';
                END IF;
                RETURN NEW;
            END;
            $$;
            CREATE TRIGGER reject_fixture_session_revocation BEFORE UPDATE ON "Sessions"
            FOR EACH ROW EXECUTE FUNCTION reject_fixture_session_revocation();
            """));
        await Expect(alice, "PUT", "/auth/password", 500, new ChangePasswordRequest(Password, "NewPassword123"));
        await Expect(alice, "GET", "/users/me", 200);
        Assert.True(await InDb(db => db.Sessions.AnyAsync(session => session.UserId == account.Id && session.RevokedAt == null)));
        await Expect(Client(), "POST", "/auth/login", 200, new LoginRequest(account.Username, Password));
        await Expect(Client(), "POST", "/auth/login", 401, new LoginRequest(account.Username, "NewPassword123"));
    }

    [Fact]
    public async Task Expired_sessions_and_invalid_bearer_tokens_are_rejected_and_current_session_can_be_revoked()
    {
        var (account, alice, _) = await Register("alice");
        await Expect(Client("invalid-token"), "GET", "/users/me", 401);
        var session = Assert.Single(await Json<SessionResponse[]>(alice, "GET", "/auth/sessions", 200));
        await InDb(async db => await db.Sessions.Where(item => item.Id == session.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.ExpiresAt, DateTimeOffset.UnixEpoch)));
        await Expect(alice, "GET", "/users/me", 401);
        using var refresh = await Send(alice, "POST", "/auth/refresh", 401, csrf: true);
        var fresh = await Json<AuthResponse>(alice, "POST", "/auth/login", 200, new LoginRequest("alice", Password));
        alice.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fresh.AccessToken);
        var current = Assert.Single(await Json<SessionResponse[]>(alice, "GET", "/auth/sessions", 200));
        Assert.True(current.IsCurrent);
        await Expect(alice, "DELETE", $"/auth/sessions/{current.Id}", 204);
        await Expect(alice, "GET", "/users/me", 401);
        Assert.True(await InDb(db => db.Sessions.AnyAsync(item => item.Id == current.Id && item.UserId == account.Id && item.RevokedAt != null)));
    }

    [Fact]
    public async Task Session_validator_requires_the_owner_and_strictly_future_expiration()
    {
        var (account, _, _) = await Register("validator_alice");
        var (other, _, _) = await Register("validator_bob");
        var session = await InDb(db => db.Sessions.SingleAsync(item => item.UserId == account.Id));
        await using var scope = Services.CreateAsyncScope();
        var validator = scope.ServiceProvider.GetRequiredService<ISessionValidator>();
        Assert.True(await validator.IsActiveAsync(account.Id, session.Id, session.ExpiresAt.AddSeconds(-1), default));
        Assert.False(await validator.IsActiveAsync(other.Id, session.Id, session.ExpiresAt.AddSeconds(-1), default));
        Assert.False(await validator.IsActiveAsync(account.Id, session.Id, session.ExpiresAt, default));
    }

    [Fact]
    public async Task Changing_only_security_stamp_invalidates_existing_access_and_refresh_tokens()
    {
        var (account, alice, _) = await Register("stamp_alice");
        await InDb(async db => await db.Users.Where(user => user.Id == account.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.SecurityStamp, Guid.NewGuid().ToString())));
        Assert.True(await InDb(db => db.Sessions.AnyAsync(session => session.UserId == account.Id && session.RevokedAt == null && session.ExpiresAt > DateTimeOffset.UtcNow)));
        await Expect(alice, "GET", "/users/me", 401);
        using var rejected = await Send(alice, "POST", "/auth/refresh", 401, csrf: true);
    }

    [Fact]
    public async Task Logout_revokes_both_sessions_when_cookie_and_bearer_are_different()
    {
        var (account, alice, auth) = await Register("logout_alice");
        var client = Client(cookies: false);
        using var login = await Send(client, "POST", "/auth/login", 200, new LoginRequest(account.Username, Password));
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie")).Split(';')[0].Split('=')[1];
        using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.TryGetProperty("refreshToken", out _));
        Assert.Equal(account.Id, json.RootElement.GetProperty("user").GetProperty("id").GetGuid());
        await Expect(Client(), "POST", "/auth/logout", 403);
        using var emptyLogout = await Send(Client(), "POST", "/auth/logout", 204, csrf: true);
        Assert.Equal(2, await InDb(db => db.Sessions.CountAsync(session => session.UserId == account.Id && session.RevokedAt == null)));
        using var logout = await Send(Client(auth.AccessToken, cookies: false), "POST", "/auth/logout", 204, refreshCookie: cookie, csrf: true);
        Assert.Contains("path=/api/v1/auth", Assert.Single(logout.Headers.GetValues("Set-Cookie")), StringComparison.OrdinalIgnoreCase);
        Assert.False(await InDb(db => db.Sessions.AnyAsync(session => session.UserId == account.Id && session.RevokedAt == null)));
        await Expect(alice, "GET", "/users/me", 401);
    }

    [Fact]
    public async Task Bearer_only_logout_revokes_just_that_session_without_a_refresh_cookie()
    {
        var (account, alice, auth) = await Register("bearer_logout");
        var other = await Json<AuthResponse>(Client(), "POST", "/auth/login", 200, new LoginRequest(account.Username, Password));
        using var logout = await Send(Client(auth.AccessToken, cookies: false), "POST", "/auth/logout", 204, csrf: true);
        await Expect(alice, "GET", "/users/me", 401);
        await Expect(Client(other.AccessToken), "GET", "/users/me", 200);
        Assert.Equal(1, await InDb(db => db.Sessions.CountAsync(session => session.UserId == account.Id && session.RevokedAt == null)));
    }

    [Fact]
    public async Task Profiles_validate_updates_keep_email_private_and_support_search()
    {
        var (account, alice, _) = await Register("alice");
        var (_, bob, _) = await Register("bob");
        Assert.Equal(account.Id, (await Json<AccountResponse>(alice, "GET", "/users/me", 200)).Id);
        await Expect(alice, "PATCH", "/users/me", 400, new { displayName = " " });
        await Expect(alice, "PATCH", "/users/me", 400, new { bio = new string('x', 501) });
        var updated = await Json<AccountResponse>(alice, "PATCH", "/users/me", 200, new { displayName = " Alice Smith ", bio = "Bio" });
        Assert.Equal("Alice Smith", updated.DisplayName);
        var profile = await Json<JsonElement>(bob, "GET", $"/users/{account.Id}", 200);
        Assert.Equal("Bio", profile.GetProperty("bio").GetString());
        Assert.False(profile.TryGetProperty("email", out _));
        var privateAccount = await Json<JsonElement>(alice, "GET", "/users/me", 200);
        Assert.Equal(account.Email, privateAccount.GetProperty("email").GetString());
        var rawSearch = await Json<JsonElement>(bob, "GET", "/users?query=SMITH", 200);
        Assert.False(rawSearch.GetProperty("items")[0].TryGetProperty("email", out _));
        var suggestions = await Json<JsonElement>(bob, "GET", "/users/suggestions", 200);
        Assert.False(suggestions.GetProperty("items")[0].GetProperty("user").TryGetProperty("email", out _));
        var found = await Json<PageResponse<ProfileResponse>>(bob, "GET", "/users?query=SMITH&pageSize=1", 200);
        Assert.Equal(account.Id, Assert.Single(found.Items).Id);
        Assert.False(found.HasMore);
        await Expect(bob, "GET", "/users?query=alice&page=0", 400);
        await Expect(bob, "GET", "/users", 400);
        await Expect(bob, "GET", $"/users/{Guid.NewGuid()}", 404);
    }

    [Fact]
    public async Task Suggestions_use_id_to_break_equal_scores_across_pages()
    {
        var (a, alice, _) = await Register("tie_alice");
        var (b, _, _) = await Register("tie_bob");
        var (c, _, _) = await Register("tie_carol");
        var first = await Json<PageResponse<UserSuggestionResponse>>(alice, "GET", "/users/suggestions?pageSize=1", 200);
        var next = await Json<PageResponse<UserSuggestionResponse>>(alice, "GET", "/users/suggestions?pageSize=1&page=2", 200);
        var items = first.Items.Concat(next.Items).ToArray();
        Assert.Equal(new[] { b.Id, c.Id }.OrderBy(id => id.ToString(), StringComparer.Ordinal), items.Select(item => item.User.Id));
        Assert.All(items, item => Assert.Equal(0, item.MutualFollowCount));
        Assert.All(items, item => Assert.Equal(0, item.FollowerCount));
        Assert.DoesNotContain(items, item => item.User.Id == a.Id);
        Assert.True(first.HasMore);
        Assert.False(next.HasMore);
    }

    [Fact]
    public async Task Avatar_upload_serves_bytes_replaces_old_file_and_rejects_invalid_data()
    {
        var (_, alice, _) = await Register("alice");
        var image = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aP6sAAAAASUVORK5CYII=");
        static MultipartFormDataContent Upload(byte[] bytes)
        {
            var file = new ByteArrayContent(bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            var form = new MultipartFormDataContent();
            form.Add(file, "image", "avatar.png");
            return form;
        }
        var first = await Json<AccountResponse>(alice, "PUT", "/users/me/avatar", 200, Upload(image));
        Assert.Equal(image, await Client().GetByteArrayAsync(first.AvatarUrl));
        await Expect(alice, "PUT", "/users/me/avatar", 400, Upload(new byte[16]));
        var second = await Json<AccountResponse>(alice, "PUT", "/users/me/avatar", 200, Upload(image));
        Assert.NotEqual(first.AvatarUrl, second.AvatarUrl);
        using var old = await Client().GetAsync(first.AvatarUrl);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, old.StatusCode);
        Assert.Equal(second.AvatarUrl, (await InDb(db => db.Users.SingleAsync())).AvatarUrl);
    }

    [Fact]
    public async Task Avatar_skin_is_persisted_shared_and_can_be_replaced_by_an_upload()
    {
        var (a, alice, _) = await Register("alice");
        var (_, bob, _) = await Register("bob");
        foreach (var skin in new[] { "sunny", "skater", "gamer", "explorer", "robot", "astronaut", "forest", "street" })
        {
            using var response = await Client().GetAsync($"/uploads/avatar-skins/{skin}.webp");
            Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("image/webp", response.Content.Headers.ContentType?.MediaType);
        }
        await Expect(alice, "PUT", "/users/me/avatar/skin", 400, new { skin = "../other" });
        var selected = await Json<AccountResponse>(alice, "PUT", "/users/me/avatar/skin", 200, new { skin = "robot" });
        Assert.Equal("/uploads/avatar-skins/robot.webp", selected.AvatarUrl);
        Assert.Equal(selected.AvatarUrl, (await Json<AccountResponse>(alice, "GET", "/users/me", 200)).AvatarUrl);
        Assert.Equal(selected.AvatarUrl, (await Json<ProfileResponse>(bob, "GET", $"/users/{a.Id}", 200)).AvatarUrl);
        var shared = await Json<AccountResponse>(bob, "PUT", "/users/me/avatar/skin", 200, new { skin = "robot" });
        Assert.Equal(selected.AvatarUrl, shared.AvatarUrl);

        var image = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aP6sAAAAASUVORK5CYII=");
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(image), "image", "avatar.png");
        var uploaded = await Json<AccountResponse>(alice, "PUT", "/users/me/avatar", 200, form);
        Assert.Equal(image, await Client().GetByteArrayAsync(uploaded.AvatarUrl));
        var changed = await Json<AccountResponse>(alice, "PUT", "/users/me/avatar/skin", 200, new { skin = "sunny" });
        Assert.Equal("/uploads/avatar-skins/sunny.webp", changed.AvatarUrl);
        using var old = await Client().GetAsync(uploaded.AvatarUrl);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, old.StatusCode);
        Assert.NotEmpty(await Client().GetByteArrayAsync(shared.AvatarUrl));
        Assert.Equal(shared.AvatarUrl, (await Json<AccountResponse>(bob, "GET", "/users/me", 200)).AvatarUrl);
    }

    [Fact]
    public async Task Catalog_avatar_retains_selected_parts_with_the_rendered_image_until_replaced()
    {
        var (_, alice, _) = await Register("alice");
        var image = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aP6sAAAAASUVORK5CYII=");
        MultipartFormDataContent Upload(string? catalog = null)
        {
            var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(image), "image", "avatar.png");
            if (catalog is not null) form.Add(new StringContent(catalog), "catalog");
            return form;
        }

        var selected = await Json<AccountResponse>(alice, "PUT", "/users/me/avatar", 200, Upload("012344"));
        Assert.StartsWith("/uploads/avatars/catalog-012344-", selected.AvatarUrl);
        Assert.Equal(image, await Client().GetByteArrayAsync(selected.AvatarUrl));
        var expanded = await Json<AccountResponse>(alice, "PUT", "/users/me/avatar", 200, Upload("0123440"));
        Assert.StartsWith("/uploads/avatars/catalog-0123440-", expanded.AvatarUrl);
        Assert.Equal(image, await Client().GetByteArrayAsync(expanded.AvatarUrl));
        var mixed = await Json<AccountResponse>(alice, "PUT", "/users/me/avatar", 200, Upload("v2253321332153"));
        Assert.StartsWith("/uploads/avatars/catalog-v2253321332153-", mixed.AvatarUrl);
        Assert.Equal(image, await Client().GetByteArrayAsync(mixed.AvatarUrl));
        await Expect(alice, "PUT", "/users/me/avatar", 400, Upload("v2253321332353"));
        Assert.Equal(mixed.AvatarUrl, (await Json<AccountResponse>(alice, "GET", "/users/me", 200)).AvatarUrl);
        var custom = await Json<AccountResponse>(alice, "PUT", "/users/me/avatar", 200, Upload());
        Assert.DoesNotContain("catalog-", custom.AvatarUrl);
        using var old = await Client().GetAsync(mixed.AvatarUrl);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, old.StatusCode);
    }
}
