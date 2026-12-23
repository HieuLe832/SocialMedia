using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Moderation;

public sealed class ModerationService(AppDbContext db, Visibility visibility, TimeProvider time)
{
    public async Task<ReportResponse> CreateAsync(Guid reporterId, CreateReportRequest request, CancellationToken cancellationToken)
    {
        if (request.TargetId == Guid.Empty)
            throw new ApiException(400, "Specify the report target.");
        var type = request.TargetType.Trim().ToLowerInvariant() switch
        {
            "post" => ReportTarget.Post,
            "comment" => ReportTarget.Comment,
            "user" => ReportTarget.User,
            _ => throw new ApiException(400, "Target type must be Post, Comment or User.")
        };
        var target = type switch
        {
            ReportTarget.Post => await visibility.Posts(reporterId).Where(post => post.Id == request.TargetId)
                .Select(post => new ReportedTarget(post.AuthorId, post.Content)).SingleOrDefaultAsync(cancellationToken),
            ReportTarget.Comment => await visibility.Comments(reporterId).Where(comment => comment.Id == request.TargetId && comment.DeletedAt == null)
                .Select(comment => new ReportedTarget(comment.AuthorId, comment.Content)).SingleOrDefaultAsync(cancellationToken),
            _ => await visibility.Users(reporterId).Where(user => user.Id == request.TargetId)
                .Select(user => new ReportedTarget(user.Id, user.UserName + " - " + user.DisplayName)).SingleOrDefaultAsync(cancellationToken)
        };
        if (target is null)
            throw new ApiException(404, "Report target not found.");
        if (target.AuthorId == reporterId)
            throw new ApiException(400, "You cannot report your own account or content.");

        var report = new Report
        {
            Id = Guid.NewGuid(), ReporterId = reporterId, TargetType = type, TargetId = request.TargetId,
            TargetPreview = target.Preview, Reason = ValidateText(request.Reason), CreatedAt = time.GetUtcNow()
        };
        db.Reports.Add(report);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ApiException(409, "You already have a pending report for this target.");
        }
        return ReportResponse.From(report);
    }

    public async Task<PageResponse<ReportResponse>> ListAsync(string status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var filter = status.Trim().ToLowerInvariant();
        var reports = db.Reports.AsNoTracking();
        if (filter != "all")
        {
            var state = filter switch
            {
                "pending" => ReportStatus.Pending,
                "resolved" => ReportStatus.Resolved,
                "dismissed" => ReportStatus.Dismissed,
                _ => throw new ApiException(400, "Status must be pending, resolved, dismissed or all.")
            };
            reports = reports.Where(report => report.Status == state);
        }
        var items = await reports.OrderByDescending(report => report.CreatedAt).ThenByDescending(report => report.Id)
            .Skip((page - 1) * pageSize).Take(pageSize + 1).ToListAsync(cancellationToken);
        return new PageResponse<ReportResponse>(items.Take(pageSize).Select(ReportResponse.From).ToArray(), page, pageSize, items.Count > pageSize);
    }

    public async Task<ReportResponse> ResolveAsync(Guid moderatorId, Guid id, ResolveReportRequest request, CancellationToken cancellationToken)
    {
        var decision = request.Decision.Trim().ToLowerInvariant();
        var notes = ValidateText(request.Notes);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var report = await db.Reports.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new ApiException(404, "Report not found.");
        if (decision != "dismiss" && !(decision == "hide" && report.TargetType != ReportTarget.User)
            && !(decision == "deactivate" && report.TargetType == ReportTarget.User))
            throw new ApiException(400, "Use dismiss for any report, hide for content, or deactivate for a user report.");
        if (decision == "deactivate" && report.TargetId == moderatorId)
            throw new ApiException(400, "You cannot deactivate your own account.");

        var status = decision == "dismiss" ? ReportStatus.Dismissed : ReportStatus.Resolved;
        var now = time.GetUtcNow();
        var claimed = await db.Reports.Where(item => item.Id == id && item.Status == ReportStatus.Pending)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, status)
                .SetProperty(item => item.ResolvedById, moderatorId).SetProperty(item => item.ResolvedAt, now)
                .SetProperty(item => item.Decision, decision).SetProperty(item => item.ResolutionNotes, notes), cancellationToken);
        if (claimed == 0)
            throw new ApiException(409, "Report has already been processed.");

        if (decision == "hide")
        {
            var changed = report.TargetType == ReportTarget.Post
                ? await db.Posts.Where(post => post.Id == report.TargetId).ExecuteUpdateAsync(update => update.SetProperty(post => post.IsHidden, true), cancellationToken)
                : await db.Comments.Where(comment => comment.Id == report.TargetId).ExecuteUpdateAsync(update => update.SetProperty(comment => comment.IsHidden, true), cancellationToken);
            if (changed == 0)
                throw new ApiException(404, "Reported content no longer exists.");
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
                throw new ApiException(404, "Reported user no longer exists.");
            await db.Sessions.Where(session => session.UserId == report.TargetId && session.RevokedAt == null)
                .ExecuteUpdateAsync(update => update.SetProperty(session => session.RevokedAt, now), cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        report.Status = status;
        report.ResolvedById = moderatorId;
        report.ResolvedAt = now;
        report.Decision = decision;
        report.ResolutionNotes = notes;
        return ReportResponse.From(report);
    }

    private static string ValidateText(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 500 || value.Contains('\0'))
            throw new ApiException(400, "Enter 1–500 characters without null characters.");
        return value.Trim();
    }

    private sealed record ReportedTarget(Guid AuthorId, string Preview);
}
