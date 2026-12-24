using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SocialMedia.Api.Data;

namespace SocialMedia.Infrastructure.Persistence;

public sealed class DatabaseReadiness(IServiceScopeFactory scopeFactory, ILogger<DatabaseReadiness> logger) : IHealthCheck
{
    private static readonly Meter Meter = new("Mach.Database");
    private static readonly Counter<long> Failures = Meter.CreateCounter<long>("mach.database.readiness.failures");
    private int previous = -1;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        var token = timeout.Token;
        var healthy = false;
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.OpenConnectionAsync(token);
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandTimeout = 2;
            command.CommandText = """
                SELECT 1
                WHERE EXISTS (SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223151402_SafetyAndMessaging')
                  AND to_regclass('"Users"') IS NOT NULL
                  AND to_regclass('"Sessions"') IS NOT NULL
                  AND to_regclass('"Posts"') IS NOT NULL
                  AND to_regclass('"Follows"') IS NOT NULL
                  AND to_regclass('"Blocks"') IS NOT NULL
                  AND to_regclass('"Messages"') IS NOT NULL
                """;
            healthy = await command.ExecuteScalarAsync(token) is not null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Do not expose the database exception or connection details.
        }
        if (!healthy) Failures.Add(1);
        var state = healthy ? 1 : 0;
        if (Interlocked.Exchange(ref previous, state) != state)
            logger.Log(healthy ? LogLevel.Information : LogLevel.Warning, "DatabaseReadiness {Ready}", healthy);
        return healthy ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    }
}
