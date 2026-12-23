using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Auth;

[ApiController]
[Route("api/v1/auth")]
[Authorize]
public sealed class AuthController(AuthService auth, IWebHostEnvironment environment) : ControllerBase
{
    private const string RefreshCookie = "socialmedia_refresh";

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AccountResponse>> Register(RegisterRequest request)
    {
        var account = await auth.RegisterAsync(request);
        return Created($"/api/v1/users/{account.Id}", account);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var pair = await auth.LoginAsync(request, cancellationToken);
        SetRefreshCookie(pair);
        return Ok(pair.Access);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        RequireCsrfHeader();
        var pair = await auth.RefreshAsync(Request.Cookies[RefreshCookie], cancellationToken);
        SetRefreshCookie(pair);
        return Ok(pair.Access);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        RequireCsrfHeader();
        Guid? sessionId = User.Identity?.IsAuthenticated == true ? User.SessionId() : null;
        await auth.LogoutAsync(Request.Cookies[RefreshCookie], sessionId, cancellationToken);
        ClearRefreshCookie();
        return NoContent();
    }

    [HttpGet("sessions")]
    [ProducesResponseType<IReadOnlyList<SessionResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<SessionResponse>>> ListSessions(CancellationToken cancellationToken) =>
        Ok(await auth.ListSessionsAsync(User.UserId(), User.SessionId(), cancellationToken));

    [HttpDelete("sessions/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSession(Guid id, CancellationToken cancellationToken)
    {
        await auth.RevokeSessionAsync(User.UserId(), id, cancellationToken);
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
        await auth.ChangePasswordAsync(User.UserId(), request, cancellationToken);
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
