using System.Text;
using SocialMedia.Application.Auth;
using SocialMedia.Application.Users;
using SocialMedia.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SocialMedia.Infrastructure.Identity;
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
var avatarDirectory = Path.Combine(builder.Environment.ContentRootPath, "uploads", "avatars");
builder.Services.AddSocialMediaInfrastructure(connectionString, avatarDirectory);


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

                var sessions = context.HttpContext.RequestServices.GetRequiredService<ISessionValidator>();
                var time = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();
                var active = await sessions.IsActiveAsync(userId, sessionId, time.GetUtcNow(), context.HttpContext.RequestAborted);
                if (!active)
                    context.Fail("The session is no longer active.");
            }
        };
    });

builder.Services.AddAuthorization();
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
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<IModeratorProvisioning>().GrantAsync(args[1]);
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

Directory.CreateDirectory(avatarDirectory);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(avatarDirectory),
    RequestPath = AvatarCommands.UrlPrefix.TrimEnd('/'),
    OnPrepareResponse = context => context.Context.Response.Headers["X-Content-Type-Options"] = "nosniff"
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program;
