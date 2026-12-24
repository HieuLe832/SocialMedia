using System.ComponentModel.DataAnnotations;

namespace SocialMedia.Api.Features.Moderation;

public sealed record CreateReportRequest([Required, StringLength(10)] string TargetType, Guid TargetId,
    [Required, StringLength(500)] string Reason);

public sealed record ResolveReportRequest([Required, StringLength(20)] string Decision, [Required, StringLength(500)] string Notes);

public sealed record ReportResponse(Guid Id, Guid ReporterId, string TargetType, Guid TargetId, string TargetPreview,
    string Reason, string Status, DateTimeOffset CreatedAt, Guid? ResolvedById, DateTimeOffset? ResolvedAt,
    string? Decision, string? ResolutionNotes);
