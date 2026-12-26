using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Application.Auth;
using SocialMedia.Application.Comments;
using SocialMedia.Application.Messages;
using SocialMedia.Application.Moderation;
using SocialMedia.Application.Notifications;
using SocialMedia.Application.Posts;
using SocialMedia.Application.SocialGraph;
using SocialMedia.Application.Users;
using SocialMedia.Infrastructure.Comments;
using SocialMedia.Infrastructure.Identity;
using SocialMedia.Infrastructure.Messages;
using SocialMedia.Infrastructure.Moderation;
using SocialMedia.Infrastructure.Notifications;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Infrastructure.Posts;
using SocialMedia.Infrastructure.SocialGraph;
using SocialMedia.Infrastructure.Storage;
using SocialMedia.Infrastructure.Users;

namespace SocialMedia.Infrastructure;

public static class ServiceRegistration
{
    public static IServiceCollection AddSocialMediaInfrastructure(this IServiceCollection services, string connectionString, string avatarDirectory, string? rabbitUri = null)
    {
        services.AddSingleton<DatabaseMetricsInterceptor>();
        services.AddDbContext<AppDbContext>((provider, options) => options.UseNpgsql(connectionString)
            .AddInterceptors(provider.GetRequiredService<DatabaseMetricsInterceptor>()));
        services.AddScoped<Visibility>();
        var delivery = new NotificationDelivery(rabbitUri);
        services.AddSingleton(delivery);
        if (delivery.Enabled)
            services.AddHostedService<RabbitNotificationWorker>();
        services.AddScoped<NotificationWriter>();
        services.AddScoped<NotificationOutbox>();
        services.AddScoped<SocialPairLock>();
        services.AddScoped<NotificationVisibility>();
        services.AddScoped<INotificationStore, EfNotificationStore>();
        services.AddScoped<INotificationInbox, EfNotificationInbox>();
        services.AddScoped<NotificationCommands>();
        services.AddScoped<MarkNotificationRead>();
        services.AddScoped<EfPostQueries>();
        services.AddScoped<IPostQueries>(provider => provider.GetRequiredService<EfPostQueries>());
        services.AddScoped<IPostWrites, EfPostWrites>();
        services.AddScoped<IPostLikes, EfPostLikes>();
        services.AddScoped<IPostBookmarks, EfPostBookmarks>();
        services.AddScoped<PostCommands>();
        services.AddScoped<ICommentStore, EfCommentStore>();
        services.AddScoped<CommentCommands>();
        services.AddScoped<IFollowStore, EfFollowStore>();
        services.AddScoped<IBlockStore, EfBlockStore>();
        services.AddScoped<RelationCommands>();
        services.AddScoped<IConversationStore, EfConversationStore>();
        services.AddScoped<ConversationCommands>();
        services.AddScoped<IReportStore, EfReportStore>();
        services.AddScoped<ReportCommands>();
        services.AddScoped<IProfileQueries, EfProfileQueries>();
        services.AddScoped<IPresenceStore, EfPresenceStore>();
        services.AddScoped<IUserAccountStore, IdentityAccountStore>();
        services.AddScoped<ProfileCommands>();
        services.AddScoped<AvatarCommands>();
        services.AddSingleton<IAvatarStorage>(provider => new AvatarStorage(avatarDirectory, provider.GetRequiredService<ILogger<AvatarStorage>>()));
        services.AddScoped<ISessionValidator, SessionValidator>();

        services.AddIdentityCore<AppUser>(options =>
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
        services.AddScoped<IAuthenticationStore, IdentityAuthentication>();
        services.AddScoped<TokenService>();
        services.AddScoped<ISessionLifecycle, SessionLifecycle>();
        services.AddScoped<Authentication>();
        services.AddScoped<SessionCommands>();
        services.AddScoped<IModeratorProvisioning, IdentityModeratorProvisioning>();
        return services;
    }
}
