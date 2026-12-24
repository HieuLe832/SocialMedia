using System.ComponentModel.DataAnnotations;
using SocialMedia.Application.Comments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Comments;

[ApiController]
[Authorize]
[Route("api/v1/comments")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class CommentsController(ICommentStore comments, CommentCommands commands) : ControllerBase
{
    [HttpPost("/api/v1/posts/{id:guid}/comments")]
    [ProducesResponseType<CommentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentResponse>> Create(Guid id, CreateCommentRequest request, CancellationToken cancellationToken)
    {
        var comment = await commands.CreateAsync(User.UserId(), id, request.Content, request.ParentCommentId, cancellationToken);
        return Created($"/api/v1/comments/{comment.Id}", comment.ToResponse());
    }

    [HttpGet("/api/v1/posts/{id:guid}/comments")]
    [ProducesResponseType<CommentPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentPageResponse>> List(Guid id,
        [FromQuery] Guid? parentCommentId,
        [FromQuery] string? cursor,
        [FromQuery, Range(1, 100)] int limit = 20,
        CancellationToken cancellationToken = default) =>
        Ok((await comments.ListAsync(User.UserId(), id, parentCommentId, cursor, limit, cancellationToken)).ToResponse());

    [HttpPatch("{id:guid}")]
    [ProducesResponseType<CommentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentResponse>> Update(Guid id, UpdateCommentRequest request, CancellationToken cancellationToken) =>
        Ok((await commands.UpdateAsync(User.UserId(), id, request.Content, cancellationToken)).ToResponse());

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await commands.DeleteAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }
}
