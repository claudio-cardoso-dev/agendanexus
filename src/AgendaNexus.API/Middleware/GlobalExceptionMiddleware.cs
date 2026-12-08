using System.Net;
using System.Text.Json;
using AgendaNexus.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AgendaNexus.API.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly HashSet<string> DuplicateErrorCodes =
    [
        "DuplicateEmail",
        "DuplicatePhone"
    ];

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
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Requisição cancelada pelo cliente: {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499;
            }
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            _logger.LogWarning(exception,
                "A resposta HTTP já foi iniciada; não é possível gravar o payload de erro.");
            return;
        }

        var (statusCode, problemDetails) = MapException(context, exception);

        if (statusCode >= (int)HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception,
                "Erro interno não tratado em {Method} {Path}. TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);
        }
        else
        {
            _logger.LogWarning(
                "Exceção tratada ({StatusCode}) em {Method} {Path}: {Message}. TraceId: {TraceId}",
                statusCode,
                context.Request.Method,
                context.Request.Path,
                exception.Message,
                context.TraceIdentifier);
        }

        problemDetails.Instance = context.Request.Path;
        problemDetails.Extensions["traceId"] = context.TraceIdentifier;

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json; charset=utf-8";

        await context.Response.WriteAsync(JsonSerializer.Serialize(problemDetails, problemDetails.GetType(), JsonOptions));
    }

    private (int StatusCode, ProblemDetails Problem) MapException(HttpContext context, Exception exception)
    {
        switch (exception)
        {
            case ValidationException validationException:
            {
                var errors = validationException.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

                var isPureConflict = validationException.Errors.Any()
                    && validationException.Errors.All(e => DuplicateErrorCodes.Contains(e.ErrorCode));

                var status = isPureConflict
                    ? StatusCodes.Status409Conflict
                    : StatusCodes.Status400BadRequest;

                var problem = new ValidationProblemDetails(errors)
                {
                    Status = status,
                    Title = isPureConflict ? "Conflito de unicidade." : "Erro de validação.",
                    Detail = isPureConflict
                        ? "Já existe um contato cadastrado com o e-mail ou telefone informado."
                        : "Um ou mais campos informados são inválidos.",
                    Type = isPureConflict
                        ? "https://tools.ietf.org/html/rfc9110#section-15.5.10"
                        : "https://tools.ietf.org/html/rfc9110#section-15.5.1"
                };

                return (status, problem);
            }

            case UnauthorizedException unauthorizedException:
                return (StatusCodes.Status401Unauthorized, new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Não autorizado.",
                    Detail = unauthorizedException.Message,
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.2"
                });

            case NotFoundException notFoundException:
                return (StatusCodes.Status404NotFound, new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Recurso não encontrado.",
                    Detail = notFoundException.Message,
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5"
                });

            case ConflictException conflictException:
                return (StatusCodes.Status409Conflict, new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Conflito de dados.",
                    Detail = conflictException.Message,
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.10"
                });

            case DomainException domainException:
                return (StatusCodes.Status400BadRequest, new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Regra de domínio violada.",
                    Detail = domainException.Message,
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
                });

            case DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pgEx }:
            {
                var detail = pgEx.ConstraintName switch
                {
                    "ux_contacts_email" or "ux_contacts_user_email" => "Já existe um contato cadastrado com este e-mail.",
                    "ux_contacts_phone" or "ux_contacts_user_phone" => "Já existe um contato cadastrado com este telefone.",
                    "ux_users_email" => "Já existe uma conta cadastrada com este e-mail.",
                    _ => "Violação de restrição de unicidade no banco de dados."
                };

                return (StatusCodes.Status409Conflict, new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Conflito de unicidade.",
                    Detail = detail,
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.10"
                });
            }

            default:
                return (StatusCodes.Status500InternalServerError, new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Erro interno no servidor.",
                    Detail = _environment.IsDevelopment()
                        ? exception.Message
                        : "Ocorreu um erro inesperado ao processar sua solicitação.",
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.6.1"
                });
        }
    }
}
