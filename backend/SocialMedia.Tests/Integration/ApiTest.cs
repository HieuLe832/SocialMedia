using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Api.Features.Auth;
using SocialMedia.Api.Features.Posts;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Tests.Integration;

public abstract class ApiTest : IAsyncLifetime
{
    protected const string Api = "/api/v1";
    protected const string Password = "ValidPassword123";
    private readonly string database = $"socialmedia_test_{Guid.NewGuid():N}";
    private readonly string contentRoot = Path.Combine(Path.GetTempPath(), $"socialmedia-test-{Guid.NewGuid():N}");
    private NpgsqlConnectionStringBuilder? admin;
    private bool created;
    private WebApplicationFactory<Program>? factory;
    private readonly List<HttpClient> clients = [];
    protected IServiceProvider Services => factory!.Services;
    protected Microsoft.AspNetCore.TestHost.TestServer Server => factory!.Server;
    protected virtual DbCommandInterceptor? CommandInterceptor => null;
    protected virtual void ConfigureHost(IWebHostBuilder builder) { }

    public async Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable("SOCIALMEDIA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Set SOCIALMEDIA_TEST_POSTGRES to a PostgreSQL connection string with CREATE DATABASE permission. See README.md.");
        admin = new NpgsqlConnectionStringBuilder(connection) { Database = "postgres", Pooling = false };
        try
        {
            await using (var server = new NpgsqlConnection(admin.ConnectionString))
            {
                await server.OpenAsync();
                await using var command = new NpgsqlCommand($"CREATE DATABASE \"{database}\"", server);
                await command.ExecuteNonQueryAsync();
                created = true;
            }
            var testConnection = new NpgsqlConnectionStringBuilder(connection) { Database = database, Pooling = false };
            Directory.CreateDirectory(contentRoot);
            factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseContentRoot(contentRoot);
                builder.UseSetting("ConnectionStrings:DefaultConnection", testConnection.ConnectionString);
                builder.UseSetting("Auth:SigningKey", "integration-test-only-signing-key-0123456789abcdef");
                builder.UseSetting("Logging:LogLevel:Default", "Warning");
                ConfigureHost(builder);
                if (CommandInterceptor is { } interceptor)
                    builder.ConfigureServices(services => services.AddDbContext<AppDbContext>(options => options.AddInterceptors(interceptor)));
            });
            Assert.Equal(contentRoot, Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath);
            await InDb(async db =>
            {
                Assert.Equal(database, db.Database.GetDbConnection().Database);
                await db.Database.MigrateAsync();
            });
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        foreach (var client in clients)
            client.Dispose();
        clients.Clear();
        try
        {
            if (factory is not null)
            {
                await factory.DisposeAsync();
                factory = null;
            }
        }
        finally
        {
            await CleanupDatabaseAndFiles();
        }
    }

    private async Task CleanupDatabaseAndFiles()
    {
        try
        {
            if (created)
            {
                await using var server = new NpgsqlConnection(admin!.ConnectionString);
                await server.OpenAsync();
                await using var command = new NpgsqlCommand($"DROP DATABASE \"{database}\" WITH (FORCE)", server);
                await command.ExecuteNonQueryAsync();
                created = false;
            }
        }
        finally
        {
            if (Directory.Exists(contentRoot))
                Directory.Delete(contentRoot, recursive: true);
        }
    }

    protected HttpClient Client(string? token = null, bool cookies = true)
    {
        var client = factory!.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = cookies,
            BaseAddress = new Uri("http://localhost")
        });
        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        clients.Add(client);
        return client;
    }

    protected async Task InDb(Func<AppDbContext, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected async Task<T> InDb<T>(Func<AppDbContext, Task<T>> action)
    {
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected static async Task<HttpResponseMessage> Send(HttpClient client, string method, string path, int status,
        object? body = null, string? refreshCookie = null, bool csrf = false)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), Api + path);
        if (body is not null)
            request.Content = body as HttpContent ?? JsonContent.Create(body);
        if (csrf)
            request.Headers.Add("X-CSRF-Protection", "1");
        if (refreshCookie is not null)
            request.Headers.Add("Cookie", $"socialmedia_refresh={refreshCookie}");
        var response = await client.SendAsync(request);
        if ((int)response.StatusCode != status)
        {
            var actual = response.StatusCode;
            var detail = await response.Content.ReadAsStringAsync();
            response.Dispose();
            Assert.Fail($"{method} {path}: expected {status}, got {(int)actual}. {detail}");
        }
        return response;
    }

    protected static async Task<T> Json<T>(HttpClient client, string method, string path, int status, object? body = null)
    {
        using var response = await Send(client, method, path, status, body);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    protected static async Task Expect(HttpClient client, string method, string path, int status, object? body = null)
    {
        using var response = await Send(client, method, path, status, body);
        if (status == 204)
            Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }

    protected static RegisterRequest Registration(string username) => new(username, $"{username}@example.test", Password, username);

    protected async Task<(AccountResponse Account, HttpClient Http, AuthResponse Auth)> Register(string username)
    {
        var client = Client();
        var account = await Json<AccountResponse>(client, "POST", "/auth/register", 201, Registration(username));
        var auth = await Json<AuthResponse>(client, "POST", "/auth/login", 200, new LoginRequest(username, Password));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (account, client, auth);
    }

    protected static Task<PostResponse> Post(HttpClient client, string content = "Test post") =>
        Json<PostResponse>(client, "POST", "/posts", 201, new WritePostRequest(content));
}
