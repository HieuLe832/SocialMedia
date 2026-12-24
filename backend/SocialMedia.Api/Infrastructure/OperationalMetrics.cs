using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace SocialMedia.Api.Infrastructure;

internal static class OperationalMetrics
{
    private static readonly Meter Meter = new("Mach.Api");
    private static readonly Counter<long> Requests = Meter.CreateCounter<long>("mach.http.requests");
    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("mach.http.request.duration", "s");
    private static readonly Counter<long> Limits = Meter.CreateCounter<long>("mach.http.rate_limited");

    public static void Record(string method, string route, int status, double elapsedMs, string? limit)
    {
        TagList tags = new() { { "method", method }, { "route", route }, { "status", status } };
        Requests.Add(1, tags);
        Duration.Record(elapsedMs / 1000, tags);
        if (status == 429)
            Limits.Add(1, new KeyValuePair<string, object?>("policy", limit ?? "IdentityLockout"));
    }
}
