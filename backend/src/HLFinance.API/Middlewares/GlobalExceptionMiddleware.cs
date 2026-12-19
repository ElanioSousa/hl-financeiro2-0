using System.Net;
using System.Text.Json;
using FluentValidation;
using HLFinance.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace HLFinance.API.Middlewares;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, detail, code, errors) = exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                "Dados inválidos.",
                "Verifique os campos informados e tente novamente.",
                "validation_error",
                validationEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())
            ),
            TenantAccessDeniedException accessEx => (
                HttpStatusCode.Forbidden,
                "Acesso negado.",
                accessEx.Message,
                accessEx.Code,
                null
            ),
            NotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                "Registro não encontrado.",
                notFoundEx.Message,
                notFoundEx.Code,
                null
            ),
            DomainException domainEx => (
                HttpStatusCode.UnprocessableEntity,
                "Regra de negócio violada.",
                domainEx.Message,
                domainEx.Code,
                null
            ),
            _ => (
                HttpStatusCode.InternalServerError,
                "Erro interno no servidor.",
                _environment.IsDevelopment()
                    ? exception.Message
                    : "Ocorreu um erro inesperado. Tente novamente mais tarde.",
                "internal_error",
                null
            )
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogWarning("Handled error {Code} ({StatusCode}) on {Method} {Path}: {Message}",
                code, (int)statusCode, context.Request.Method, context.Request.Path, exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problemDetails.Extensions["code"] = code;
        problemDetails.Extensions["traceId"] = context.TraceIdentifier;
        if (errors is not null)
        {
            problemDetails.Extensions["errors"] = errors;
        }

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(problemDetails));
    }
}
