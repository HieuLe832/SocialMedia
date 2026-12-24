using System.ComponentModel.DataAnnotations;
using SocialMedia.Application.Messages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Messages;

[ApiController]
[Authorize]
[Route("api/v1/conversations")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class ConversationsController(IConversationStore conversations, ConversationCommands commands) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ConversationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ConversationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversationResponse>> Open(OpenConversationRequest request, CancellationToken cancellationToken)
    {
        var (conversation, created) = await commands.OpenAsync(User.UserId(), request.UserId, cancellationToken);
        return created ? Created($"/api/v1/conversations/{conversation.Id}/messages", conversation.ToResponse()) : Ok(conversation.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType<ConversationPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ConversationPageResponse>> List([FromQuery] string? cursor,
        [FromQuery, Range(1, 100)] int limit = 20, CancellationToken cancellationToken = default) =>
        Ok((await conversations.ListAsync(User.UserId(), cursor, limit, cancellationToken)).ToResponse());

    [HttpGet("{id:guid}/messages")]
    [ProducesResponseType<MessagePageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessagePageResponse>> Messages(Guid id, [FromQuery, Range(1, long.MaxValue)] long? before,
        [FromQuery, Range(1, 100)] int limit = 20, CancellationToken cancellationToken = default) =>
        Ok((await conversations.MessagesAsync(User.UserId(), id, before, limit, cancellationToken)).ToResponse());

    [HttpPost("{id:guid}/messages")]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageResponse>> Send(Guid id, SendMessageRequest request, CancellationToken cancellationToken)
    {
        var message = await commands.SendAsync(User.UserId(), id, request.Content, cancellationToken);
        return Created($"/api/v1/conversations/{id}/messages", message.ToResponse());
    }

    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Read(Guid id, ReadConversationRequest request, CancellationToken cancellationToken)
    {
        await commands.MarkReadAsync(User.UserId(), id, request.MessageId, cancellationToken);
        return NoContent();
    }
}
