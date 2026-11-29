using System.Net;
using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Salon.Domain.Common;

namespace Salon.API.Middleware;

/// <summary>
/// Global exception handler. Sits in the middleware pipeline and catches every
/// unhandled exception before it reaches the client.
///
/// Maps known exception types to the correct HTTP status codes so the frontend
/// always receives a structured, predictable error response — never a raw 500 stack trace.
///
/// Response shape (consistent across ALL error responses):
/// {
///   "error": "Human-readable message the frontend can show directly.",
///   "code":  "MACHINE_READABLE_CODE"
/// }
/// </summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedException or UnauthorizedAccessException)
                _logger.LogWarning(ex, "Auth failure: {Message}", ex.Message);
            else
                _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);

            await HandleExceptionAsync(context, ex);
        }
    }

    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var (statusCode, errorCode, message) = exception switch
        {
            DomainException domainEx =>
                (HttpStatusCode.BadRequest, "DOMAIN_RULE_VIOLATED", domainEx.Message),

            NotFoundException notFoundEx =>
                (HttpStatusCode.NotFound, "NOT_FOUND", notFoundEx.Message),

            ValidationException validationEx =>
                (HttpStatusCode.BadRequest, "VALIDATION_FAILED",
                    string.Join("; ", validationEx.Errors.Select(e => e.ErrorMessage))),

            DbUpdateConcurrencyException =>
                (HttpStatusCode.Conflict, "CONCURRENCY_CONFLICT",
                    "The record was modified by another user. Please reload and try again."),

            UnauthorizedException unauthorizedEx =>
                (HttpStatusCode.Unauthorized, "UNAUTHORIZED", unauthorizedEx.Message),

            UnauthorizedAccessException unauthorizedAccessEx =>
                (HttpStatusCode.Unauthorized, "UNAUTHORIZED", unauthorizedAccessEx.Message),

            ApplicationException appEx =>
                (HttpStatusCode.BadRequest, "BAD_REQUEST", appEx.Message),

            _ => (
                HttpStatusCode.InternalServerError,
                "INTERNAL_ERROR",
                _env.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred. Please try again.")
        };

        context.Response.StatusCode = (int)statusCode;

        var response = JsonSerializer.Serialize(
            new { error = message, code = errorCode },
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        return context.Response.WriteAsync(response);
    }
}