using SocialMedia.Domain.Moderation;

namespace SocialMedia.Tests.Unit;

public sealed class ReportDecisionTests
{
    [Theory]
    [InlineData(ReportTarget.Post, "dismiss", false, ReportStatus.Dismissed)]
    [InlineData(ReportTarget.Comment, "hide", false, ReportStatus.Resolved)]
    [InlineData(ReportTarget.Comment, "dismiss", false, ReportStatus.Dismissed)]
    [InlineData(ReportTarget.User, "dismiss", false, ReportStatus.Dismissed)]
    [InlineData(ReportTarget.Post, " HIDE ", false, ReportStatus.Resolved)]
    [InlineData(ReportTarget.User, "dismiss", true, ReportStatus.Dismissed)]
    [InlineData(ReportTarget.User, "deactivate", false, ReportStatus.Resolved)]
    public void Valid_decisions_are_normalized(ReportTarget target, string decision, bool self, ReportStatus status)
    {
        var result = ReportDecisionPolicy.Evaluate(target, decision, self);
        Assert.Null(result.Error);
        Assert.Equal(status, result.Status);
        Assert.Equal(decision.Trim().ToLowerInvariant(), result.Decision);
    }

    [Theory]
    [InlineData(ReportTarget.Post, "deactivate", false)]
    [InlineData(ReportTarget.Comment, "deactivate", false)]
    [InlineData(ReportTarget.User, "hide", false)]
    [InlineData(ReportTarget.User, "hide", true)]
    [InlineData(ReportTarget.User, "deactivate", true)]
    [InlineData(ReportTarget.Comment, "unsupported", false)]
    public void Invalid_decisions_are_rejected(ReportTarget target, string decision, bool self)
    {
        Assert.NotNull(ReportDecisionPolicy.Evaluate(target, decision, self).Error);
    }
}
