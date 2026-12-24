using SocialMedia.Domain.Content;
using SocialMedia.Domain.Moderation;
using SocialMedia.Application.Users;

namespace SocialMedia.Application.Moderation;

public sealed class ReportCommands(IReportStore reports)
{
    public Task<ReportResult> CreateAsync(Guid reporterId, string targetType, Guid targetId, string reason, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("ReportCommands.CreateAsync");
        if (targetId == Guid.Empty)
            throw new UseCaseException(ErrorKind.Validation, "Specify the report target.");
        var type = targetType.Trim().ToLowerInvariant() switch
        {
            "post" => ReportTarget.Post,
            "comment" => ReportTarget.Comment,
            "user" => ReportTarget.User,
            _ => throw new UseCaseException(ErrorKind.Validation, "Target type must be Post, Comment or User.")
        };
        return reports.CreateAsync(reporterId, type, targetId, reason, cancellationToken);
    }

    public Task<PageResult<ReportResult>> ListAsync(string status, int page, int pageSize, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("ReportCommands.ListAsync");
        ReportStatus? filter = status.Trim().ToLowerInvariant() switch
        {
            "all" => null,
            "pending" => ReportStatus.Pending,
            "resolved" => ReportStatus.Resolved,
            "dismissed" => ReportStatus.Dismissed,
            _ => throw new UseCaseException(ErrorKind.Validation, "Status must be pending, resolved, dismissed or all.")
        };
        return reports.ListAsync(filter, page, pageSize, cancellationToken);
    }

    public Task<ReportResult> ResolveAsync(Guid moderatorId, Guid id, string decision, string notes, CancellationToken cancellationToken)
    {
        using var layerActivity = LayerActivity.Start("ReportCommands.ResolveAsync");
        return reports.ResolveAsync(moderatorId, id, decision, NormalizeText(notes), cancellationToken);
    }

    public static string NormalizeText(string value) => ContentRules.TryNormalize(value, 500, out var normalized)
        ? normalized : throw new UseCaseException(ErrorKind.Validation, "Enter 1–500 characters without null characters.");
}
