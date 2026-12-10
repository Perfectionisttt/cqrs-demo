using System.Text.Json;
using CqrsDemo.Application.Common.Exceptions;
using CqrsDemo.Domain.Common;
using FluentValidation;

namespace CqrsDemo.Api.Middleware;

/// <summary>
/// One place that turns the exceptions the application layer throws into HTTP responses:
///   ValidationException -> 400 with the list of field errors
///   BadHttpRequestException -> 400, the request body could not be read
///   DomainException     -> 400 with the rule that was broken
///   NotFoundException   -> 404
///   anything else       -> 500, without leaking the stack trace to the caller
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException exception)
        {
            var errors = exception.Errors
                .Select(error => new { field = error.PropertyName, message = error.ErrorMessage });

            await WriteProblemAsync(context, StatusCodes.Status400BadRequest, "Validation failed", errors);
        }
        catch (BadHttpRequestException exception)
        {
            // The body was not valid JSON, or a field had the wrong type. That is the
            // caller's mistake, not ours, so it is a 400 and not a 500.
            await WriteProblemAsync(context, StatusCodes.Status400BadRequest, exception.Message);
        }
        catch (DomainException exception)
        {
            await WriteProblemAsync(context, StatusCodes.Status400BadRequest, exception.Message);
        }
        catch (NotFoundException exception)
        {
            await WriteProblemAsync(context, StatusCodes.Status404NotFound, exception.Message);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unhandled exception for {Path}", context.Request.Path);

            await WriteProblemAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "Something went wrong. Check the server log for details.");
        }
    }

    private static async Task WriteProblemAsync(
        HttpContext context,
        int statusCode,
        string title,
        object? errors = null)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new
        {
            status = statusCode,
            title,
            traceId = context.TraceIdentifier,
            errors
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
