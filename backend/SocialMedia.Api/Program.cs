using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Features.Auth;
using SocialMedia.Api.Features.Comments;
using SocialMedia.Api.Features.Notifications;
using SocialMedia.Api.Features.Moderation;
using SocialMedia.Api.Features.Messages;
using SocialMedia.Api.Features.Posts;
using SocialMedia.Api.Features.SocialGraph;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

var moderatorCommand = args.Length == 2 && args[0] == "grant-moderator";
var builder = WebApplication.CreateBuilder(moderatorCommand ? [] : args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Set ConnectionStrings__DefaultConnection.");
var authSection = builder.Configuration.GetRequiredSection(AuthOptions.SectionName);
var auth = authSection.Get<AuthOptions>() ?? throw new InvalidOperationException("Configure Auth options.");
if (Encoding.UTF8.GetByteCount(auth.SigningKey) < 32)
    throw new InvalidOperationException("Set Auth__SigningKey to a random secret of at least 32 bytes.");
if (auth.AccessTokenMinutes <= 0 || auth.RefreshTokenDays <= 0)
    throw new InvalidOperationException("Auth token lifetimes must be positive.");

builder.Services.Configure<AuthOptions>(authSection);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_.-";
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager();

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
            OnTokenValidated = async context =>
            {
                var principal = context.Principal!;
                if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var userId) ||
                    !Guid.TryParse(principal.FindFirst("sid")?.Value, out var sessionId))
                {
                    context.Fail("Invalid token claims.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var time = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();
                var now = time.GetUtcNow();
                var active = await db.Sessions.AnyAsync(session => session.Id == sessionId && session.UserId == userId
                    && session.RevokedAt == null && session.ExpiresAt > now && session.User.IsActive
                    && session.SecurityStamp == session.User.SecurityStamp, context.HttpContext.RequestAborted);
                if (!active)
                    context.Fail("The session is no longer active.");
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<PostService>();
builder.Services.AddScoped<Visibility>();
builder.Services.AddScoped<NotificationWriter>();
builder.Services.AddScoped<CommentService>();
builder.Services.AddScoped<FollowService>();
builder.Services.AddScoped<SocialPairLock>();
builder.Services.AddScoped<BlockService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<ModerationService>();
builder.Services.AddScoped<ConversationService>();
builder.Services.AddSingleton<AvatarStorage>();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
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
    await ModeratorProvisioning.GrantAsync(app.Services, args[1]);
    Console.WriteLine("Moderator role granted.");
    return;
}
app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "SocialMedia API v1"));
}

var avatarDirectory = AvatarStorage.DirectoryPath(app.Environment);
Directory.CreateDirectory(avatarDirectory);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(avatarDirectory),
    RequestPath = AvatarStorage.UrlPrefix.TrimEnd('/'),
    OnPrepareResponse = context => context.Context.Response.Headers["X-Content-Type-Options"] = "nosniff"
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program;
