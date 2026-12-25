using System.Diagnostics;
using Microsoft.AspNetCore.Routing;

namespace SocialMedia.Api.Infrastructure;

public sealed class RequestSummaryMiddleware(RequestDelegate next, ILogger<RequestSummaryMiddleware> logger)
{
    public static string TraceId(HttpContext context) =>
        Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;

    public async Task InvokeAsync(HttpContext context, SystemActivityPublisher activityPublisher)
    {
        var traceId = TraceId(context);
        using var scope = logger.BeginScope(new Dictionary<string, object?> { ["TraceId"] = traceId });
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        route = route is not null ? "/" + route.TrimStart('/') :
            context.Request.Path.StartsWithSegments("/uploads/avatars") ? "/uploads/avatars/{file}" :
            context.Request.Path.StartsWithSegments("/uploads/avatar-skins") ? "/uploads/avatar-skins/{file}" : "unmatched";
        var method = context.Request.Method;
        if (method is not ("GET" or "HEAD" or "POST" or "PUT" or "PATCH" or "DELETE" or "OPTIONS"))
            method = "OTHER";
        var api = context.Request.Path.StartsWithSegments("/api/v1");
        var avatar = context.Request.Path.StartsWithSegments("/uploads/avatars");
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Trace-Id"] = traceId;
            if (api)
                context.Response.Headers.CacheControl = "no-store";
            if (avatar && context.Response.StatusCode >= 400)
            {
                context.Response.Headers.CacheControl = "private, no-cache";
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            }
            return Task.CompletedTask;
        });

        var start = Stopwatch.GetTimestamp();
        using var activity = api ? activityPublisher.Begin(method, route.Replace(":guid", "")) : null;
        try
        {
            await next(context);
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            var cancelled = context.RequestAborted.IsCancellationRequested;
            var status = cancelled ? 499 : context.Response.StatusCode;
            var level = cancelled ? LogLevel.Information : status >= 500 ? LogLevel.Error :
                status == 429 || elapsed >= 1000 ? LogLevel.Warning : LogLevel.Information;
            activity?.Complete(status, elapsed);
            if (api)
                OperationalMetrics.Record(method, route, status, elapsed, context.Items["RateLimitPolicy"] as string);
            logger.Log(level, new EventId(1001, "RequestCompleted"),
                "RequestCompleted {TraceId} {Method} {Route} {StatusCode} {ElapsedMs} {Outcome} {RateLimitPolicy} {FailureType}",
                traceId, method, route, status, elapsed, cancelled ? "cancelled" : "completed", context.Items["RateLimitPolicy"] ?? (status == 429 ? "IdentityLockout" : null), context.Items["FailureType"]);
        }
    }
}
