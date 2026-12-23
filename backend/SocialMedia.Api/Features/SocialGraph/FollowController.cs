using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.SocialGraph;

[ApiController]
[Authorize]
[Route("api/v1/users/{id:guid}")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class FollowController(FollowService follows) : ControllerBase
{
    [HttpPut("follow")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Follow(Guid id, CancellationToken cancellationToken)
    {
        await follows.FollowAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("follow")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Unfollow(Guid id, CancellationToken cancellationToken)
    {
        await follows.UnfollowAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpGet("followers")]
    [ProducesResponseType<PageResponse<UserSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageResponse<UserSummaryResponse>>> Followers(Guid id,
        [FromQuery, Range(1, 10000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await follows.FollowersAsync(User.UserId(), id, page, pageSize, cancellationToken));

    [HttpGet("following")]
    [ProducesResponseType<PageResponse<UserSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageResponse<UserSummaryResponse>>> Following(Guid id,
        [FromQuery, Range(1, 10000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await follows.FollowingAsync(User.UserId(), id, page, pageSize, cancellationToken));
}
