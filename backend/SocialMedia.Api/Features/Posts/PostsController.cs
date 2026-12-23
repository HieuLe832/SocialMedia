using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Posts;

[ApiController]
[Authorize]
[Route("api/v1/posts")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class PostsController(PostService posts) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<PostResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PostResponse>> Create(WritePostRequest request, CancellationToken cancellationToken)
    {
        var post = await posts.CreateAsync(User.UserId(), request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = post.Id }, post);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<PostResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await posts.GetAsync(User.UserId(), id, cancellationToken));

    [HttpPatch("{id:guid}")]
    [ProducesResponseType<PostResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostResponse>> Update(Guid id, WritePostRequest request, CancellationToken cancellationToken) =>
        Ok(await posts.UpdateAsync(User.UserId(), id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await posts.DeleteAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpGet("/api/v1/feed")]
    [ProducesResponseType<PostPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PostPageResponse>> Feed(
        [FromQuery] string? cursor,
        [FromQuery, Range(1, 100)] int limit = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await posts.FeedAsync(User.UserId(), cursor, limit, cancellationToken));

    [HttpGet("/api/v1/users/{id:guid}/posts")]
    [ProducesResponseType<PostPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostPageResponse>> UserPosts(
        Guid id,
        [FromQuery] string? cursor,
        [FromQuery, Range(1, 100)] int limit = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await posts.UserPostsAsync(User.UserId(), id, cursor, limit, cancellationToken));

    [HttpPut("{id:guid}/like")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Like(Guid id, CancellationToken cancellationToken)
    {
        await posts.LikeAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/like")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unlike(Guid id, CancellationToken cancellationToken)
    {
        await posts.UnlikeAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }
}
