using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Application;

namespace SocialMedia.Api.Features.Diagnostics;

public sealed record ConcurrencyRequest(int Workers);

[ApiController]
[AllowAnonymous]
[Route("api/v1/system/concurrency")]
public sealed class ConcurrencyController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ConcurrencyResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<ConcurrencyResult> Run(ConcurrencyRequest request, CancellationToken cancellationToken) =>
        ConcurrencyLab.RunAsync(request.Workers, cancellationToken);
}
