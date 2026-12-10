using Microsoft.AspNetCore.Mvc;
using Agenda.Api.Exceptions;

namespace Agenda.Api.Middlewares;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger)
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

        catch (EmailJaCadastradoException exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status409Conflict;

            var problema = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflito ao processar a solicitação.",
                Detail = exception.Message,
                Instance = context.Request.Path.Value
            };

            await context.Response.WriteAsJsonAsync(
                problema,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }

        catch (CredenciaisInvalidasException exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            var problema = new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Credenciais inválidas.",
                Detail = exception.Message,
                Instance = context.Request.Path.Value
            };

            await context.Response.WriteAsJsonAsync(
                problema,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }

        catch (ClienteComAgendamentoException exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status409Conflict;

            var problema = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Exclusão não permitida.",
                Detail = exception.Message,
                Instance = context.Request.Path.Value
            };

            await context.Response.WriteAsJsonAsync(
                problema,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }

        catch (ValidacaoException exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status400BadRequest;

            var problema = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Dados inválidos.",
                Detail = exception.Message,
                Instance = context.Request.Path.Value
            };

            await context.Response.WriteAsJsonAsync(
                problema,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }

        catch (ServicoComAgendamentoException exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status409Conflict;

            var problema = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Exclusão não permitida.",
                Detail = exception.Message,
                Instance = context.Request.Path.Value
            };

            await context.Response.WriteAsJsonAsync(
                problema,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }

        catch (ConflitoAgendamentoException exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status409Conflict;

            var problema = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflito de horário.",
                Detail = exception.Message,
                Instance = context.Request.Path.Value
            };

            await context.Response.WriteAsJsonAsync(
                problema,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }

        catch (AlteracaoStatusNaoPermitidaException exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status409Conflict;

            var problema = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Alteração de status não permitida.",
                Detail = exception.Message,
                Instance = context.Request.Path.Value
            };

            await context.Response.WriteAsJsonAsync(
                problema,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }

        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Erro inesperado ao processar a requisição.");

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode =
                StatusCodes.Status500InternalServerError;

            var problema = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Erro interno do servidor.",
                Detail = "Não foi possível concluir a solicitação.",
                Instance = context.Request.Path.Value
            };

            await context.Response.WriteAsJsonAsync(
                problema,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }
    }
}