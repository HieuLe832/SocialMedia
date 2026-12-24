using System.Data.Common;
using System.Diagnostics.Metrics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SocialMedia.Infrastructure.Persistence;

internal sealed class DatabaseMetricsInterceptor : DbCommandInterceptor
{
    private static readonly Meter Meter = new("Mach.Database");
    private static readonly Histogram<double> Latency = Meter.CreateHistogram<double>("mach.database.command.duration", "s");

    private static void Record(CommandEndEventData data, string outcome) =>
        Latency.Record(data.Duration.TotalSeconds,
            new KeyValuePair<string, object?>("operation", data.ExecuteMethod.ToString()),
            new KeyValuePair<string, object?>("outcome", outcome));

    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
    {
        Record(eventData, "ok");
        return ValueTask.FromResult(result);
    }

    public override ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Record(eventData, "ok");
        return ValueTask.FromResult(result);
    }

    public override ValueTask<object?> ScalarExecutedAsync(DbCommand command, CommandExecutedEventData eventData, object? result, CancellationToken cancellationToken = default)
    {
        Record(eventData, "ok");
        return ValueTask.FromResult(result);
    }

    public override Task CommandFailedAsync(DbCommand command, CommandErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        Record(eventData, "error");
        return Task.CompletedTask;
    }
}
