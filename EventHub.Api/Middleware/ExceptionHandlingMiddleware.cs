using System.Diagnostics;
using EventHub.Application.Exceptions;
using EventHub.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted) throw;
            await WriteProblemAsync(context, exception);
        }
    }

    private async Task WriteProblemAsync(HttpContext context, Exception exception)
    {
        var (status, title) = exception switch
        {
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            NotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            ConflictException => (StatusCodes.Status409Conflict, "Resource conflict"),
            ValidationException => (StatusCodes.Status422UnprocessableEntity, "Business rule violation"),
            InvalidFileUploadException => (StatusCodes.Status400BadRequest, "Invalid cover image"),
            InvalidCredentialsException => (StatusCodes.Status401Unauthorized, "Invalid credentials"),
            InvalidRefreshTokenException => (StatusCodes.Status401Unauthorized, "Invalid refresh token"),
            ExternalServiceUnavailableException => (StatusCodes.Status503ServiceUnavailable, "External service unavailable"),
            EventAlreadyStartedException => (StatusCodes.Status422UnprocessableEntity, "Registration closed"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };

        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception for {Method} {Path}, traceId {TraceId}", context.Request.Method, context.Request.Path, traceId);
        else
            logger.LogInformation("Request {Method} {Path} failed with {Status}: {Message}, traceId {TraceId}", context.Request.Method, context.Request.Path, status, exception.Message, traceId);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = status == StatusCodes.Status500InternalServerError ? "The server could not complete the request." : exception.Message,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = traceId;

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json", context.RequestAborted);
    }
}
