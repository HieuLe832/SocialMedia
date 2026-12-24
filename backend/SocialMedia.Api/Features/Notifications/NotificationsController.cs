using System.ComponentModel.DataAnnotations;
using SocialMedia.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Notifications;

[ApiController]
[Authorize]
[Route("api/v1/notifications")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class NotificationsController(INotificationInbox notifications, NotificationCommands commands, MarkNotificationRead markRead) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<NotificationPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<NotificationPageResponse>> List(
        [FromQuery] bool unreadOnly = false, [FromQuery] string? cursor = null,
        [FromQuery, Range(1, 100)] int limit = 20, CancellationToken cancellationToken = default) =>
        Ok((await notifications.ListAsync(User.UserId(), unreadOnly, cursor, limit, cancellationToken)).ToResponse());

    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await markRead.ExecuteAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        await commands.MarkAllReadAsync(User.UserId(), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await commands.DeleteAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }
}
