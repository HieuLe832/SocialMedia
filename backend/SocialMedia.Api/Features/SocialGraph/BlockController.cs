using System.ComponentModel.DataAnnotations;
using SocialMedia.Application.SocialGraph;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.SocialGraph;

[ApiController]
[Authorize]
[Route("api/v1/users")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class BlockController(IBlockStore blocks, RelationCommands commands) : ControllerBase
{
    [HttpPut("{id:guid}/block")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Block(Guid id, CancellationToken cancellationToken)
    {
        await commands.BlockAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/block")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Unblock(Guid id, CancellationToken cancellationToken)
    {
        await commands.UnblockAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpGet("me/blocks")]
    [ProducesResponseType<PageResponse<UserSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PageResponse<UserSummaryResponse>>> List(
        [FromQuery, Range(1, 10000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok((await blocks.ListAsync(User.UserId(), page, pageSize, cancellationToken)).ToResponse(item => item.ToResponse()));
}
