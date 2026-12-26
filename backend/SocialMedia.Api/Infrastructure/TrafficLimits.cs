using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace SocialMedia.Api.Infrastructure;

public sealed class TrafficLimits(IConfiguration configuration, IProblemDetailsService problems) : IDisposable
{
    private readonly PartitionedRateLimiter<HttpContext> ip = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var address = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return Window(address, configuration.GetValue("TrafficLimits:Global", 600), TimeSpan.FromMinutes(1));
    });
    private readonly PartitionedRateLimiter<HttpContext> actions = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var policy = Policy(context);
        if (policy is null)
            return RateLimitPartition.GetNoLimiter("bypass");
        var (name, defaultLimit, minutes, byIp) = policy.Value;
        var identity = byIp ? context.Connection.RemoteIpAddress?.ToString() ?? "unknown" : context.User.FindFirstValue("sub");
        if (identity is null)
            return RateLimitPartition.GetNoLimiter("bypass");
        return Window(name + ":" + identity, configuration.GetValue("TrafficLimits:" + name, defaultLimit), TimeSpan.FromMinutes(minutes));
    });

    private static RateLimitPartition<string> Window(string key, int count, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new()
        {
            PermitLimit = count,
            Window = window,
            QueueLimit = 0,
            AutoReplenishment = true
        });

    internal static (string Name, int Limit, int Minutes, bool ByIp)? Policy(HttpContext context) =>
        Policy(context.Request.Method, (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText?.TrimStart('/'));

    internal static (string Name, int Limit, int Minutes, bool ByIp)? Policy(string method, string? route) =>
        (method, route) switch
        {
            ("POST", "api/v1/system/concurrency") => ("Concurrency", 12, 1, true),
            ("POST", "api/v1/auth/login") => ("Login", 30, 1, true),
            ("POST", "api/v1/auth/register") => ("Register", 10, 1, true),
            ("POST", "api/v1/auth/refresh") => ("Refresh", 60, 1, true),
            ("GET", "api/v1/users" or "api/v1/users/suggestions" or "api/v1/posts/search") => ("Search", 60, 1, false),
            ("POST", "api/v1/posts") => ("Posts", 20, 1, false),
            ("POST", "api/v1/posts/{id:guid}/comments") => ("Comments", 40, 1, false),
            ("POST", "api/v1/conversations/{id:guid}/messages") => ("Messages", 60, 1, false),
            ("PUT", "api/v1/users/me/avatar" or "api/v1/users/me/avatar/skin") => ("Avatar", 5, 1, false),
            ("POST", "api/v1/reports") => ("Reports", 10, 10, false),
            _ => null
        };

    public async Task LimitIp(HttpContext context, RequestDelegate next)
    {
        if (!context.Request.Path.StartsWithSegments("/api/v1") &&
            !context.Request.Path.StartsWithSegments(SystemActivityHub.Path) &&
            !context.Request.Path.StartsWithSegments(PresenceHub.Path))
        {
            await next(context);
            return;
        }
        using var lease = ip.AttemptAcquire(context);
        if (lease.IsAcquired)
            await next(context);
        else
            await Reject(context, lease, "Global");
    }

    public async Task LimitAction(HttpContext context, RequestDelegate next)
    {
        using var lease = actions.AttemptAcquire(context);
        if (lease.IsAcquired)
            await next(context);
        else
            await Reject(context, lease, Policy(context)?.Name ?? "Unknown");
    }

    private async Task Reject(HttpContext context, RateLimitLease lease, string policy)
    {
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
            context.Response.Headers.RetryAfter = Math.Max(1, Math.Ceiling(retry.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        context.Items["RateLimitPolicy"] = policy;
        await problems.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = 429,
                Title = "Request limit exceeded. Please try again later.",
                Extensions = { ["code"] = "rate_limited" }
            }
        });
    }

    public void Dispose()
    {
        ip.Dispose();
        actions.Dispose();
    }
}
