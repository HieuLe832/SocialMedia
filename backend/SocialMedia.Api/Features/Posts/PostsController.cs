using System.ComponentModel.DataAnnotations;
using SocialMedia.Application.Posts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Posts;

[ApiController]
[Authorize]
[Route("api/v1/posts")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class PostsController(IPostQueries queries, PostCommands commands, IPostWrites writes, IPostLikes likes, IPostBookmarks bookmarks) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(3 * 1024 * 1024)]
    [ProducesResponseType<PostResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PostResponse>> Create(WritePostRequest request, CancellationToken cancellationToken)
    {
        var post = await commands.CreateAsync(User.UserId(), request.Content, request.Image, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = post.Id }, post.ToResponse());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<PostResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok((await queries.GetAsync(User.UserId(), id, cancellationToken)).ToResponse());

    [HttpGet("{id:guid}/image")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Image(Guid id, CancellationToken cancellationToken)
    {
        var image = await queries.GetImageAsync(User.UserId(), id, cancellationToken);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(image.Data, image.ContentType);
    }

    [HttpPatch("{id:guid}")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    [ProducesResponseType<PostResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostResponse>> Update(Guid id, EditPostRequest request, CancellationToken cancellationToken) =>
        Ok((await commands.UpdateAsync(User.UserId(), id, request.Content, request.Image, request.RemoveImage, cancellationToken)).ToResponse());

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await writes.DeleteAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpGet("/api/v1/feed")]
    [ProducesResponseType<PostPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PostPageResponse>> Feed(
        [FromQuery] string? cursor,
        [FromQuery, Range(1, 100)] int limit = 20,
        CancellationToken cancellationToken = default) =>
        Ok((await queries.FeedAsync(User.UserId(), cursor, limit, cancellationToken)).ToResponse());

    [HttpGet("/api/v1/users/{id:guid}/posts")]
    [ProducesResponseType<PostPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostPageResponse>> UserPosts(
        Guid id,
        [FromQuery] string? cursor,
        [FromQuery, Range(1, 100)] int limit = 20,
        CancellationToken cancellationToken = default) =>
        Ok((await queries.UserPostsAsync(User.UserId(), id, cursor, limit, cancellationToken)).ToResponse());

    [HttpGet("search")]
    [ProducesResponseType<PostPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PostPageResponse>> Search(
        [FromQuery, Required, StringLength(100)] string query, [FromQuery] string? cursor,
        [FromQuery, Range(1, 100)] int limit = 20, CancellationToken cancellationToken = default) =>
        Ok((await queries.SearchAsync(User.UserId(), query, cursor, limit, cancellationToken)).ToResponse());

    [HttpPut("/api/v1/users/me/pinned-post")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Pin(PinPostRequest request, CancellationToken cancellationToken)
    {
        await writes.PinAsync(User.UserId(), request.PostId, cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/like")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Like(Guid id, CancellationToken cancellationToken)
    {
        await likes.LikeAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/like")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unlike(Guid id, CancellationToken cancellationToken)
    {
        await likes.UnlikeAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/likes")]
    [ProducesResponseType<PageResponse<UserSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageResponse<UserSummaryResponse>>> Likes(Guid id,
        [FromQuery, Range(1, 10000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok((await likes.LikesAsync(User.UserId(), id, page, pageSize, cancellationToken)).ToResponse(item => item.ToResponse()));

    [HttpPut("{id:guid}/bookmark")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Bookmark(Guid id, CancellationToken cancellationToken)
    {
        await bookmarks.BookmarkAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/bookmark")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveBookmark(Guid id, CancellationToken cancellationToken)
    {
        await bookmarks.RemoveBookmarkAsync(User.UserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpGet("/api/v1/users/me/bookmarks")]
    [ProducesResponseType<BookmarkPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BookmarkPageResponse>> Bookmarks(
        [FromQuery] string? cursor,
        [FromQuery, Range(1, 100)] int limit = 20,
        CancellationToken cancellationToken = default) =>
        Ok((await bookmarks.BookmarksAsync(User.UserId(), cursor, limit, cancellationToken)).ToResponse());
}
