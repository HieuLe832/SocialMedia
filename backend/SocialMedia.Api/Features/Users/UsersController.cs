using System.ComponentModel.DataAnnotations;
using SocialMedia.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Users;

[ApiController]
[Authorize]
[Route("api/v1/users")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class UsersController(IProfileQueries queries, ProfileCommands profiles, AvatarCommands avatars) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountResponse>> GetMe() => Ok((await profiles.GetMeAsync(User.UserId())).ToResponse());

    [HttpPatch("me")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AccountResponse>> UpdateMe(UpdateProfileRequest request) =>
        Ok((await profiles.UpdateAsync(User.UserId(), new UpdateProfileInput(request.DisplayName, request.Bio))).ToResponse());

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileResponse>> GetProfile(Guid id, CancellationToken cancellationToken) =>
        Ok((await queries.GetProfileAsync(User.UserId(), id, cancellationToken)).ToResponse());

    [HttpGet]
    [ProducesResponseType<PageResponse<ProfileResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PageResponse<ProfileResponse>>> Search(
        [FromQuery, Required, StringLength(80)] string query,
        [FromQuery, Range(1, 10000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok((await queries.SearchAsync(User.UserId(), query, page, pageSize, cancellationToken)).ToResponse(item => item.ToResponse()));

    [HttpGet("suggestions")]
    [ProducesResponseType<PageResponse<UserSuggestionResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PageResponse<UserSuggestionResponse>>> Suggestions(
        [FromQuery, Range(1, 10000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok((await queries.SuggestionsAsync(User.UserId(), page, pageSize, cancellationToken)).ToResponse(item => item.ToResponse()));

    [HttpPut("me/avatar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(AvatarCommands.MaxFileSize + 16 * 1024)]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<AccountResponse>> UpdateAvatar([Required] IFormFile image, CancellationToken cancellationToken, [FromForm, StringLength(AvatarCommands.MaxCatalogCodeLength)] string? catalog = null)
    {
        await using var stream = image.OpenReadStream();
        return Ok((await avatars.UpdateAsync(User.UserId(), stream, image.Length, cancellationToken, catalog)).ToResponse());
    }

    [HttpPut("me/avatar/skin")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AccountResponse>> SelectAvatarSkin(AvatarSkinRequest request) =>
        Ok((await avatars.SetSkinAsync(User.UserId(), request.Skin)).ToResponse());
}
