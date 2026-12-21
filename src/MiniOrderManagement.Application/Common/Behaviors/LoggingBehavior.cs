using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MiniOrderManagement.Application.Common.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger
) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken
    )
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Handling {RequestName}", typeof(TRequest).Name);
        try
        {
            return await next();
        }
        finally
        {
            logger.LogInformation(
                "Handled {RequestName} in {ElapsedMilliseconds} ms",
                typeof(TRequest).Name,
                stopwatch.ElapsedMilliseconds
            );
        }
    }
}
