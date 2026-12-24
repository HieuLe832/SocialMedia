using System.ComponentModel.DataAnnotations;
using SocialMedia.Application.Moderation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Features.Users;
using SocialMedia.Api.Infrastructure;

namespace SocialMedia.Api.Features.Moderation;

[ApiController]
[Authorize]
[Route("api/v1/reports")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class ReportsController(ReportCommands moderation) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReportResponse>> Create(CreateReportRequest request, CancellationToken cancellationToken)
    {
        var report = await moderation.CreateAsync(User.UserId(), request.TargetType, request.TargetId, request.Reason, cancellationToken);
        return Created($"/api/v1/reports/{report.Id}", report.ToResponse());
    }

    [Authorize(Roles = "Moderator")]
    [HttpGet("/api/v1/moderation/reports")]
    [ProducesResponseType<PageResponse<ReportResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PageResponse<ReportResponse>>> List(
        [FromQuery] string status = "pending", [FromQuery, Range(1, 10000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20, CancellationToken cancellationToken = default) =>
        Ok((await moderation.ListAsync(status, page, pageSize, cancellationToken)).ToResponse(item => item.ToResponse()));

    [Authorize(Roles = "Moderator")]
    [HttpPatch("/api/v1/moderation/reports/{id:guid}")]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReportResponse>> Resolve(Guid id, ResolveReportRequest request, CancellationToken cancellationToken) =>
        Ok((await moderation.ResolveAsync(User.UserId(), id, request.Decision, request.Notes, cancellationToken)).ToResponse());
}
