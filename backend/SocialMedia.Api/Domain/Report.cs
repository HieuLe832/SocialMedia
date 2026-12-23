namespace SocialMedia.Api.Domain;

public enum ReportTarget
{
    Post,
    Comment,
    User
}

public enum ReportStatus
{
    Pending,
    Resolved,
    Dismissed
}

public sealed class Report
{
    public Guid Id { get; set; }
    public Guid ReporterId { get; set; }
    public AppUser Reporter { get; set; } = null!;
    public ReportTarget TargetType { get; set; }
    public Guid TargetId { get; set; }
    public string TargetPreview { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public ReportStatus Status { get; set; } = ReportStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? ResolvedById { get; set; }
    public AppUser? ResolvedBy { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? Decision { get; set; }
    public string? ResolutionNotes { get; set; }
}
