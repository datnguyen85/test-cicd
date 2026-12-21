using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MiniOrderManagement.Application;

namespace MiniOrderManagement.Api;

public sealed class ApiExceptionHandler(
    IProblemDetailsService writer,
    ILogger<ApiExceptionHandler> log
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext c, Exception e, CancellationToken ct)
    {
        var (status, title) = e switch
        {
            NotFoundException => (404, "Not found"),
            ConflictException => (409, "Business conflict"),
            AppValidationException or ArgumentException => (400, "Validation failed"),
            _ => (500, "Unexpected error"),
        };
        c.Response.StatusCode = status;
        if (status == 500)
            log.LogError(e, "Unhandled exception");
        return await writer.TryWriteAsync(
            new()
            {
                HttpContext = c,
                ProblemDetails = new ProblemDetails
                {
                    Status = status,
                    Title = title,
                    Detail = e.Message,
                },
            }
        );
    }
}
