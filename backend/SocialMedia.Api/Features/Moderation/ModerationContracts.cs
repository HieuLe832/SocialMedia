using System.ComponentModel.DataAnnotations;
using SocialMedia.Api.Domain;

namespace SocialMedia.Api.Features.Moderation;

public sealed record CreateReportRequest([Required, StringLength(10)] string TargetType, Guid TargetId,
    [Required, StringLength(500)] string Reason);

public sealed record ResolveReportRequest([Required, StringLength(20)] string Decision, [Required, StringLength(500)] string Notes);

public sealed record ReportResponse(Guid Id, Guid ReporterId, string TargetType, Guid TargetId, string TargetPreview,
    string Reason, string Status, DateTimeOffset CreatedAt, Guid? ResolvedById, DateTimeOffset? ResolvedAt,
    string? Decision, string? ResolutionNotes)
{
    public static ReportResponse From(Report report) => new(report.Id, report.ReporterId, report.TargetType.ToString(),
        report.TargetId, report.TargetPreview, report.Reason, report.Status.ToString(), report.CreatedAt,
        report.ResolvedById, report.ResolvedAt, report.Decision, report.ResolutionNotes);
}
