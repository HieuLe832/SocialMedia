using System.ComponentModel.DataAnnotations;
using SocialMedia.Application.Comments;
using SocialMedia.Api.Features.Users;

namespace SocialMedia.Api.Features.Comments;

public sealed record CreateCommentRequest([Required, StringLength(CommentCommands.MaxContentLength)] string Content, Guid? ParentCommentId);

public sealed record UpdateCommentRequest([Required, StringLength(CommentCommands.MaxContentLength)] string Content);

public sealed record CommentResponse(Guid Id, Guid PostId, Guid? ParentCommentId, UserSummaryResponse Author,
    string? Content, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, bool IsDeleted, int ReplyCount);

public sealed record CommentPageResponse(IReadOnlyList<CommentResponse> Items, string? NextCursor);
