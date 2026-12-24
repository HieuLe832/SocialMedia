using Microsoft.AspNetCore.Diagnostics;
using SocialMedia.Application;
using Microsoft.AspNetCore.Mvc;

namespace SocialMedia.Api.Infrastructure;

public sealed class ApiExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var status = exception switch
        {
            ApiException error => error.StatusCode,
            UseCaseException error => error.Kind switch
            {
                ErrorKind.Validation => 400,
                ErrorKind.Unauthorized => 401,
                ErrorKind.Forbidden => 403,
                ErrorKind.NotFound => 404,
                ErrorKind.Conflict => 409,
                ErrorKind.Locked => 429,
                _ => 0
            },
            _ => 0
        };
        if (status == 0)
        {
            status = StatusCodes.Status500InternalServerError;
            httpContext.Items["FailureType"] = exception.GetType().Name;
        }
        httpContext.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = status >= 500 ? "An unexpected server error occurred." : exception.Message
            }
        });
    }
}
