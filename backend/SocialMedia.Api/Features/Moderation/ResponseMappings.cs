using SocialMedia.Application.Moderation;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Moderation;

internal static class ResponseMappings
{
    public static ReportResponse ToResponse(this ReportResult value) =>
        new(value.Id, value.ReporterId, value.TargetType, value.TargetId, value.TargetPreview, value.Reason, value.Status, value.CreatedAt, value.ResolvedById, value.ResolvedAt, value.Decision, value.ResolutionNotes);
}
