using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CqrsDemo.Application.Common.Behaviors;

/// <summary>
/// A second pipeline behavior: logs the name of every command and query and how long it
/// took. Useful when you want to see the flow while you are learning.
/// </summary>
public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        _logger.LogInformation("Handling {RequestName}", requestName);

        var stopwatch = Stopwatch.StartNew();
        var response = await next();
        stopwatch.Stop();

        _logger.LogInformation("Handled {RequestName} in {ElapsedMilliseconds} ms",
            requestName, stopwatch.ElapsedMilliseconds);

        return response;
    }
}
