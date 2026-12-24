using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Infrastructure.Persistence;
using SocialMedia.Application;
using SocialMedia.Application.Moderation;
using SocialMedia.Application.Users;
using SocialMedia.Domain.Moderation;

namespace SocialMedia.Infrastructure.Moderation;

internal sealed class EfReportStore(AppDbContext db, Visibility visibility, TimeProvider time, ILogger<EfReportStore> logger) : IReportStore
{
    public async Task<ReportResult> CreateAsync(Guid reporterId, ReportTarget type, Guid targetId, string reason, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfReportStore.CreateAsync");
        var target = type switch
        {
            ReportTarget.Post => await visibility.Posts(reporterId).Where(post => post.Id == targetId)
                .Select(post => new ReportedTarget(post.AuthorId, post.Content)).SingleOrDefaultAsync(cancellationToken),
            ReportTarget.Comment => await visibility.Comments(reporterId).Where(comment => comment.Id == targetId && comment.DeletedAt == null)
                .Select(comment => new ReportedTarget(comment.AuthorId, comment.Content)).SingleOrDefaultAsync(cancellationToken),
            _ => await visibility.Users(reporterId).Where(user => user.Id == targetId)
                .Select(user => new ReportedTarget(user.Id, user.UserName + " - " + user.DisplayName)).SingleOrDefaultAsync(cancellationToken)
        };
        if (target is null)
            throw new UseCaseException(ErrorKind.NotFound, "Report target not found.");
        if (target.AuthorId == reporterId)
            throw new UseCaseException(ErrorKind.Validation, "You cannot report your own account or content.");

        var report = new Report
        {
            Id = Guid.NewGuid(), ReporterId = reporterId, TargetType = type, TargetId = targetId,
            TargetPreview = target.Preview, Reason = ReportCommands.NormalizeText(reason), CreatedAt = time.GetUtcNow()
        };
        db.Reports.Add(report);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new UseCaseException(ErrorKind.Conflict, "You already have a pending report for this target.");
        }
        return MapReport(report);
    }

    public async Task<PageResult<ReportResult>> ListAsync(ReportStatus? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfReportStore.ListAsync");
        var reports = db.Reports.AsNoTracking();
        if (status is { } state)
            reports = reports.Where(report => report.Status == state);
        var items = await reports.OrderByDescending(report => report.CreatedAt).ThenByDescending(report => report.Id)
            .Skip((page - 1) * pageSize).Take(pageSize + 1).ToListAsync(cancellationToken);
        return new PageResult<ReportResult>(items.Take(pageSize).Select(MapReport).ToArray(), page, pageSize, items.Count > pageSize);
    }

    public async Task<ReportResult> ResolveAsync(Guid moderatorId, Guid id, string decisionText, string notes, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("EfReportStore.ResolveAsync");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var report = await db.Reports.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new UseCaseException(ErrorKind.NotFound, "Report not found.");
        var result = ReportDecisionPolicy.Evaluate(report.TargetType, decisionText, report.TargetId == moderatorId);
        if (result.Error == ReportDecisionError.InvalidDecision)
            throw new UseCaseException(ErrorKind.Validation, "Use dismiss for any report, hide for content, or deactivate for a user report.");
        if (result.Error == ReportDecisionError.SelfDeactivation)
            throw new UseCaseException(ErrorKind.Validation, "You cannot deactivate your own account.");
        var decision = result.Decision;
        var status = result.Status;
        var now = time.GetUtcNow();
        var claimed = await db.Reports.Where(item => item.Id == id && item.Status == ReportStatus.Pending)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, status)
                .SetProperty(item => item.ResolvedById, moderatorId).SetProperty(item => item.ResolvedAt, now)
                .SetProperty(item => item.Decision, decision).SetProperty(item => item.ResolutionNotes, notes), cancellationToken);
        if (claimed == 0)
            throw new UseCaseException(ErrorKind.Conflict, "Report has already been processed.");

        if (decision == "hide")
        {
            var changed = report.TargetType == ReportTarget.Post
                ? await db.Posts.Where(post => post.Id == report.TargetId).ExecuteUpdateAsync(update => update.SetProperty(post => post.IsHidden, true), cancellationToken)
                : await db.Comments.Where(comment => comment.Id == report.TargetId).ExecuteUpdateAsync(update => update.SetProperty(comment => comment.IsHidden, true), cancellationToken);
            if (changed == 0)
                throw new UseCaseException(ErrorKind.NotFound, "Reported content no longer exists.");
        }
        if (decision == "deactivate")
        {
            var concurrencyStamp = Guid.NewGuid().ToString();
            var securityStamp = Guid.NewGuid().ToString();
            var changed = await db.Users.Where(user => user.Id == report.TargetId)
                .ExecuteUpdateAsync(update => update.SetProperty(user => user.IsActive, false)
                    .SetProperty(user => user.ConcurrencyStamp, concurrencyStamp)
                    .SetProperty(user => user.SecurityStamp, securityStamp), cancellationToken);
            if (changed == 0)
                throw new UseCaseException(ErrorKind.NotFound, "Reported user no longer exists.");
            await db.Sessions.Where(session => session.UserId == report.TargetId && session.RevokedAt == null)
                .ExecuteUpdateAsync(update => update.SetProperty(session => session.RevokedAt, now), cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("ModerationCommitted {Decision} {TargetType}", decision, report.TargetType);
        report.Status = status;
        report.ResolvedById = moderatorId;
        report.ResolvedAt = now;
        report.Decision = decision;
        report.ResolutionNotes = notes;
        return MapReport(report);
    }

    private sealed record ReportedTarget(Guid AuthorId, string Preview);

    private static ReportResult MapReport(Report report) => new(report.Id, report.ReporterId, report.TargetType.ToString(),
        report.TargetId, report.TargetPreview, report.Reason, report.Status.ToString(), report.CreatedAt,
        report.ResolvedById, report.ResolvedAt, report.Decision, report.ResolutionNotes);
}
