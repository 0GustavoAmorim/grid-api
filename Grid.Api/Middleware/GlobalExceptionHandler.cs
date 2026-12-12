using Grid.Domain.Comum.Excecoes;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Middleware;

/// <summary>Tratador global de exceções retornando respostas padronizadas no formato RFC 7807 Problem Details.</summary>
internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, titulo, detalhe, codigoErro) = exception switch
        {
            RegraNegocioException regraEx => (
                StatusCodes.Status422UnprocessableEntity,
                "Regra de negócio violada",
                regraEx.Message,
                regraEx.Codigo),
            RecursoNaoEncontradoException naoEncontradoEx => (
                StatusCodes.Status404NotFound,
                "Recurso não encontrado",
                naoEncontradoEx.Message,
                "RECURSO.NAO_ENCONTRADO"),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Não autenticado",
                "Autenticação obrigatória para acessar este recurso.",
                "AUTH.NAO_AUTENTICADO"),
            ArgumentException => (
                StatusCodes.Status400BadRequest,
                "Requisição inválida",
                "Um ou mais parâmetros informados são inválidos.",
                "REQUISICAO.INVALIDA"),
            InvalidOperationException => (
                StatusCodes.Status409Conflict,
                "Conflito de estado",
                "A operação solicitada conflita com o estado atual do recurso.",
                "RECURSO.CONFLITO"),
            _ => (0, (string?)null, (string?)null, (string?)null)
        };

        if (statusCode == 0)
            return false;

        logger.LogWarning(exception, "Exceção tratada pela API [{CodigoErro}]: {Titulo}", codigoErro, titulo);

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = titulo,
            Detail = detalhe,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["codigoErro"] = codigoErro;

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);

        return true;
    }
}
