using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Data;
using Npgsql;
using SocialMedia.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Net;
using System.Text;
using SocialMedia.Application.Auth;
using SocialMedia.Application.Notifications;
using SocialMedia.Application.Users;
using SocialMedia.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SocialMedia.Infrastructure.Identity;
using SocialMedia.Api.Infrastructure;

if (args is ["probe"] or ["probe-live"])
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try
    {
        Environment.ExitCode = (await probe.GetAsync("http://127.0.0.1:8081/health/" + (args[0] == "probe" ? "ready" : "live"))).IsSuccessStatusCode ? 0 : 1;
    }
    catch (HttpRequestException) { Environment.ExitCode = 1; }
    catch (TaskCanceledException) { Environment.ExitCode = 1; }
    return;
}
var migrateCommand = args is ["migrate"];
var moderatorCommand = args.Length == 2 && args[0] == "grant-moderator";
var builder = WebApplication.CreateBuilder(moderatorCommand || migrateCommand ? [] : args);
if (builder.Environment.IsProduction())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole(options =>
    {
        options.UseUtcTimestamp = true;
        options.IncludeScopes = true;
        options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    });
    // Framework messages can contain raw paths, SQL and exception details.
    builder.Logging.AddFilter("Microsoft", LogLevel.None);
    builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.None);
    builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
    builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.None);
    builder.Logging.AddFilter("Npgsql", LogLevel.None);
}
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Set ConnectionStrings__DefaultConnection.");
if (builder.Configuration["Operations:DatabasePasswordFile"] is { } passwordPath)
{
    var credentials = new NpgsqlConnectionStringBuilder(connectionString) { Password = ReadSecret(passwordPath) };
    connectionString = credentials.ConnectionString;
}
if (migrateCommand)
{
    builder.Services.AddSocialMediaInfrastructure(connectionString, Path.GetTempPath());
    await using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await db.Database.ExecuteSqlRawAsync("REVOKE INSERT, UPDATE, DELETE ON \"__EFMigrationsHistory\" FROM mach_api");
    Console.WriteLine("Database migration completed.");
    return;
}
if (builder.Configuration["Operations:JwtSigningKeyFile"] is { } keyPath)
    builder.Configuration["Auth:SigningKey"] = ReadSecret(keyPath);
var authSection = builder.Configuration.GetRequiredSection(AuthOptions.SectionName);
var auth = authSection.Get<AuthOptions>() ?? throw new InvalidOperationException("Configure Auth options.");
if (Encoding.UTF8.GetByteCount(auth.SigningKey) < 32)
    throw new InvalidOperationException("Set Auth__SigningKey to a random secret of at least 32 bytes.");
if (auth.AccessTokenMinutes <= 0 || auth.RefreshTokenDays <= 0)
    throw new InvalidOperationException("Auth token lifetimes must be positive.");

builder.Services.Configure<AuthOptions>(authSection);
builder.Services.AddSingleton(TimeProvider.System);
var avatarDirectory = Path.Combine(builder.Environment.ContentRootPath, "uploads", "avatars");
builder.Services.AddSocialMediaInfrastructure(connectionString, avatarDirectory, builder.Configuration["RabbitMQ:Uri"]);


builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = auth.Issuer,
            ValidateAudience = true,
            ValidAudience = auth.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(auth.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // Browser WebSockets and SSE carry the bearer token in a query parameter.
                var path = context.HttpContext.Request.Path;
                if ((path == SystemActivityHub.Path || path == PresenceHub.Path) &&
                    context.Request.Query.TryGetValue("access_token", out var token))
                    context.Token = token;
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var principal = context.Principal!;
                if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var userId) ||
                    !Guid.TryParse(principal.FindFirst("sid")?.Value, out var sessionId))
                {
                    context.Fail("Invalid token claims.");
                    return;
                }

                var sessions = context.HttpContext.RequestServices.GetRequiredService<ISessionValidator>();
                var time = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();
                var active = await sessions.IsActiveAsync(userId, sessionId, time.GetUtcNow(), context.HttpContext.RequestAborted);
                if (!active)
                    context.Fail("The session is no longer active.");
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddSignalR();
builder.Services.AddSingleton<PresenceTracker>();
builder.Services.AddSingleton<INotificationSignal, NotificationSignal>();
builder.Services.AddSingleton<Microsoft.AspNetCore.SignalR.IUserIdProvider, SubjectUserIdProvider>();
builder.Services.AddSingleton<SystemActivityPublisher>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<SystemActivityPublisher>());
var publicSystemActivity = builder.Configuration.GetValue("SystemActivity:AllowAnonymous", builder.Environment.IsDevelopment());
builder.Services.AddSingleton<TrafficLimits>();
if (builder.Configuration.GetValue<bool>("Monitoring:Enabled"))
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("mach-api"))
        .WithMetrics(metrics => metrics
            .AddMeter("Mach.Api", "Mach.Database", "System.Runtime")
            .AddView("mach.http.request.duration", new ExplicitBucketHistogramConfiguration
            {
                Boundaries = [0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10]
            })
            .AddView("mach.database.command.duration", new ExplicitBucketHistogramConfiguration
            {
                Boundaries = [0.001, 0.0025, 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5]
            })
            .AddOtlpExporter((exporter, reader) =>
            {
                exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
                exporter.Endpoint = new Uri(builder.Configuration["Monitoring:Endpoint"]
                    ?? "http://prometheus:9090/api/v1/otlp/v1/metrics");
                exporter.TimeoutMilliseconds = 3000;
                reader.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 15000;
                reader.PeriodicExportingMetricReaderOptions.ExportTimeoutMilliseconds = 4000;
            }));
}
builder.Services.AddSingleton<DatabaseReadiness>();
builder.Services.AddHealthChecks().AddCheck<DatabaseReadiness>("database", tags: ["ready"], timeout: TimeSpan.FromSeconds(2));
var operationsPort = builder.Configuration.GetValue("Operations:Port", 8081);
if (IPAddress.TryParse(builder.Configuration["Operations:TrustedProxy"], out var trustedProxy))
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        options.KnownProxies.Add(trustedProxy);
        options.ForwardLimit = 1;
    });
}
builder.Services.AddControllers(options => options.Filters.Add<SystemActivityActionFilter>());
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = RequestSummaryMiddleware.TraceId(context.HttpContext);
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "SocialMedia API";
        document.Info.Version = "v1";
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            }
        };
        return Task.CompletedTask;
    });
    options.AddOperationTransformer((operation, context, _) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var requiresAuth = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();
        if (requiresAuth)
        {
            operation.Security = [new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            }];
        }
        operation.Responses ??= new OpenApiResponses();
        if (!operation.Responses.ContainsKey("429"))
            operation.Responses["429"] = new OpenApiResponse { Description = "Request rate limit exceeded." };
        foreach (var response in operation.Responses.Values)
        {
            if (response is OpenApiResponse concrete)
            {
                concrete.Headers ??= new Dictionary<string, IOpenApiHeader>();
                if (ReferenceEquals(response, operation.Responses["429"]))
                    concrete.Headers["Retry-After"] = new OpenApiHeader
                    {
                        Description = "Seconds until a traffic-limited request may be retried; absent for account lockout.",
                        Schema = new OpenApiSchema { Type = JsonSchemaType.Integer }
                    };
                concrete.Headers["X-Trace-Id"] = new OpenApiHeader
                {
                    Description = "Server-generated request correlation ID.",
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String }
                };
            }
        }
        if (context.Description.RelativePath is "api/v1/auth/refresh" or "api/v1/auth/logout")
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-CSRF-Protection",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Set this header to 1 when sending the refresh cookie.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
        }
        return Task.CompletedTask;
    });
});

var app = builder.Build();
if (moderatorCommand)
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<IModeratorProvisioning>().GrantAsync(args[1]);
    Console.WriteLine("Moderator role granted.");
    return;
}
if (trustedProxy is not null)
    app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    var probe = context.Request.Path == "/health/live" || context.Request.Path == "/health/ready";
    if (probe != (context.Connection.LocalPort == operationsPort))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next(context);
});
app.UseRouting();
app.UseWhen(context => context.Connection.LocalPort != operationsPort, branch => branch.UseMiddleware<RequestSummaryMiddleware>());
app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "SocialMedia API v1"));
}

Directory.CreateDirectory(avatarDirectory);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(Path.Combine(AppContext.BaseDirectory, "AvatarSkins")),
    RequestPath = AvatarCommands.SkinUrlPrefix.TrimEnd('/'),
    OnPrepareResponse = context =>
    {
        context.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Context.Response.Headers.CacheControl = "public, max-age=86400";
    }
});
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(avatarDirectory),
    RequestPath = AvatarCommands.UrlPrefix.TrimEnd('/'),
    OnPrepareResponse = context =>
    {
        context.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Context.Response.Headers.CacheControl = "private, no-cache";
    }
});

app.Use((context, next) => context.RequestServices.GetRequiredService<TrafficLimits>().LimitIp(context, next));
app.UseAuthentication();
app.UseAuthorization();
app.Use((context, next) => context.RequestServices.GetRequiredService<TrafficLimits>().LimitAction(context, next));
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).ExcludeFromDescription();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).ExcludeFromDescription();
app.MapControllers();
app.MapHub<PresenceHub>(PresenceHub.Path, options =>
{
    options.CloseOnAuthenticationExpiration = true;
}).ExcludeFromDescription();
var systemActivity = app.MapHub<SystemActivityHub>(SystemActivityHub.Path, options =>
{
    options.CloseOnAuthenticationExpiration = true;
}).ExcludeFromDescription();
if (!publicSystemActivity)
    systemActivity.RequireAuthorization(policy => policy.RequireRole("Moderator"));
app.Run();

static string ReadSecret(string path)
{
    if (!File.Exists(path))
        throw new InvalidOperationException("Missing required secret file.");
    var value = File.ReadAllText(path).Trim();
    if (string.IsNullOrEmpty(value))
        throw new InvalidOperationException("Required secret is empty.");
    return value;
}

public partial class Program;
