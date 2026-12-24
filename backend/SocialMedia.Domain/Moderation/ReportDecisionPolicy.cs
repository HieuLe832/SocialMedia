namespace SocialMedia.Domain.Moderation;

public enum ReportTarget { Post, Comment, User }
public enum ReportStatus { Pending, Resolved, Dismissed }
public enum ReportDecisionError { InvalidDecision, SelfDeactivation }

public readonly record struct ReportDecision(string Decision, ReportStatus Status, ReportDecisionError? Error);

public static class ReportDecisionPolicy
{
    public static ReportDecision Evaluate(ReportTarget target, string decision, bool isSelf)
    {
        using var layerActivity = LayerActivity.Start("ReportDecisionPolicy.Evaluate");
        var normalized = decision.Trim().ToLowerInvariant();
        return normalized switch
        {
            "dismiss" => new(normalized, ReportStatus.Dismissed, null),
            "hide" when target is ReportTarget.Post or ReportTarget.Comment => new(normalized, ReportStatus.Resolved, null),
            "deactivate" when target == ReportTarget.User && !isSelf => new(normalized, ReportStatus.Resolved, null),
            "deactivate" when target == ReportTarget.User => new(normalized, ReportStatus.Pending, ReportDecisionError.SelfDeactivation),
            _ => new(normalized, ReportStatus.Pending, ReportDecisionError.InvalidDecision)
        };
    }
}
