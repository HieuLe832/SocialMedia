using SocialMedia.Domain.Moderation;
using SocialMedia.Application.Users;

namespace SocialMedia.Application.Moderation;

public interface IReportStore
{
    Task<ReportResult> CreateAsync(Guid reporterId, ReportTarget type, Guid targetId, string reason, CancellationToken cancellationToken);
    Task<PageResult<ReportResult>> ListAsync(ReportStatus? status, int page, int pageSize, CancellationToken cancellationToken);
    Task<ReportResult> ResolveAsync(Guid moderatorId, Guid id, string decisionText, string notes, CancellationToken cancellationToken);
}
