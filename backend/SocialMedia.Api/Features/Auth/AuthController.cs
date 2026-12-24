using Microsoft.AspNetCore.Authorization;
using SocialMedia.Application.Auth;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Auth;

[ApiController]
[Route("api/v1/auth")]
[Authorize]
public sealed class AuthController(Authentication auth, SessionCommands sessionCommands, ISessionLifecycle sessions, IWebHostEnvironment environment) : ControllerBase
{
    private const string RefreshCookie = "socialmedia_refresh";

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AccountResponse>> Register(RegisterRequest request)
    {
        var account = await auth.RegisterAsync(request.Username, request.Email, request.Password, request.DisplayName);
        return Created($"/api/v1/users/{account.Id}", account.ToResponse());
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var pair = await auth.LoginAsync(request.Login, request.Password, cancellationToken);
        SetRefreshCookie(pair);
        return Ok(pair.Access.ToResponse());
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        RequireCsrfHeader();
        var pair = await sessionCommands.RefreshAsync(Request.Cookies[RefreshCookie], cancellationToken);
        SetRefreshCookie(pair);
        return Ok(pair.Access.ToResponse());
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        RequireCsrfHeader();
        Guid? sessionId = User.Identity?.IsAuthenticated == true ? User.SessionId() : null;
        await sessionCommands.LogoutAsync(Request.Cookies[RefreshCookie], sessionId, cancellationToken);
        ClearRefreshCookie();
        return NoContent();
    }

    [HttpGet("sessions")]
    [ProducesResponseType<IReadOnlyList<SessionResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<SessionResponse>>> ListSessions(CancellationToken cancellationToken) =>
        Ok((await sessions.ListSessionsAsync(User.UserId(), User.SessionId(), cancellationToken)).Select(item => item.ToResponse()).ToArray());

    [HttpDelete("sessions/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSession(Guid id, CancellationToken cancellationToken)
    {
        await sessions.RevokeSessionAsync(User.UserId(), id, cancellationToken);
        if (id == User.SessionId())
            ClearRefreshCookie();
        return NoContent();
    }

    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await sessions.ChangePasswordAsync(User.UserId(), request.CurrentPassword, request.NewPassword, cancellationToken);
        ClearRefreshCookie();
        return NoContent();
    }

    private void SetRefreshCookie(TokenPair pair)
    {
        var cookie = CookieSettings();
        cookie.Expires = pair.RefreshExpiresAt;
        Response.Cookies.Append(RefreshCookie, pair.RefreshToken, cookie);
        Response.Headers.CacheControl = "no-store";
    }

    private void ClearRefreshCookie() => Response.Cookies.Delete(RefreshCookie, CookieSettings());

    private CookieOptions CookieSettings() => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment() || Request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = "/api/v1/auth",
        IsEssential = true
    };

    private void RequireCsrfHeader()
    {
        if (Request.Headers["X-CSRF-Protection"] != "1")
            throw new ApiException(403, "Missing CSRF protection header.");
    }
}
