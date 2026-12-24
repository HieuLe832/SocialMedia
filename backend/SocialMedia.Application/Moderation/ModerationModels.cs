using SocialMedia.Application.Users;

namespace SocialMedia.Application.Moderation;

public sealed record ReportResult(Guid Id,
    Guid ReporterId,
    string TargetType,
    Guid TargetId,
    string TargetPreview,
    string Reason,
    string Status,
    DateTimeOffset CreatedAt,
    Guid? ResolvedById,
    DateTimeOffset? ResolvedAt,
    string? Decision,
    string? ResolutionNotes);
