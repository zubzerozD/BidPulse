using System.Net;
using System.Text.Json;
using BidPulse.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace BidPulse.Api.Middleware;

/// <summary>
/// Middleware global de excepciones que transforma errores en respuestas RFC 7807 (ProblemDetails).
/// </summary>
public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, detail, errors) = exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                "Error de validación",
                "Uno o más campos no cumplen con las reglas de validación.",
                validationEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),

            DomainException domainEx => (
                HttpStatusCode.BadRequest,
                "Violación de regla de negocio",
                domainEx.Message,
                null),

            NotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                "Recurso no encontrado",
                notFoundEx.Message,
                null),

            ConflictException conflictEx => (
                HttpStatusCode.Conflict,
                "Conflicto de recurso",
                conflictEx.Message,
                null),

            UnauthorizedAccessException unauthorizedEx => (
                HttpStatusCode.Unauthorized,
                "No autorizado",
                unauthorizedEx.Message,
                null),

            _ => (
                HttpStatusCode.InternalServerError,
                "Error interno del servidor",
                "Ha ocurrido un error inesperado al procesar la solicitud.",
                null)
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception on {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }
        else
        {
            logger.LogWarning("Handled {StatusCode} ({Title}) on {Method} {Path}: {Detail}",
                (int)statusCode, title, context.Request.Method, context.Request.Path, detail);
        }

        var problem = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
            Type = $"https://httpstatuses.com/{(int)statusCode}"
        };

        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }
}
