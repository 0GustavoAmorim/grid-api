using Grid.Api.Middleware;
using Grid.Application.Comum.Excecoes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task TryHandleAsync_DeveRetornar422ComCodigoErro_QuandoRegraNegocioException()
    {
        var problemDetailsService = new ProblemDetailsServiceFalso();
        var handler = new GlobalExceptionHandler(problemDetailsService, NullLogger<GlobalExceptionHandler>.Instance);
        var httpContext = CriarHttpContext("/api/v1/rotas");
        var excecao = new RegraNegocioException("ROTA.NOME_DUPLICADO", "Já existe uma rota com este nome.");

        var tratado = await handler.TryHandleAsync(httpContext, excecao, CancellationToken.None);

        Assert.True(tratado);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, httpContext.Response.StatusCode);
        Assert.NotNull(problemDetailsService.ContextoCapturado);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, problemDetailsService.ContextoCapturado.ProblemDetails.Status);
        Assert.Equal("Regra de negócio violada", problemDetailsService.ContextoCapturado.ProblemDetails.Title);
        Assert.Equal("Já existe uma rota com este nome.", problemDetailsService.ContextoCapturado.ProblemDetails.Detail);
        Assert.Equal("/api/v1/rotas", problemDetailsService.ContextoCapturado.ProblemDetails.Instance);
        Assert.Equal("ROTA.NOME_DUPLICADO", problemDetailsService.ContextoCapturado.ProblemDetails.Extensions["codigoErro"]);
        Assert.Same(excecao, problemDetailsService.ContextoCapturado.Exception);
    }

    [Fact]
    public async Task TryHandleAsync_DeveRetornar404_QuandoRecursoNaoEncontradoException()
    {
        var problemDetailsService = new ProblemDetailsServiceFalso();
        var handler = new GlobalExceptionHandler(problemDetailsService, NullLogger<GlobalExceptionHandler>.Instance);
        var httpContext = CriarHttpContext("/api/v1/rotas/123");
        var excecao = new RecursoNaoEncontradoException("Rota não encontrada.");

        var tratado = await handler.TryHandleAsync(httpContext, excecao, CancellationToken.None);

        Assert.True(tratado);
        Assert.Equal(StatusCodes.Status404NotFound, httpContext.Response.StatusCode);
        Assert.NotNull(problemDetailsService.ContextoCapturado);
        Assert.Equal(StatusCodes.Status404NotFound, problemDetailsService.ContextoCapturado.ProblemDetails.Status);
        Assert.Equal("Recurso não encontrado", problemDetailsService.ContextoCapturado.ProblemDetails.Title);
        Assert.Equal("Rota não encontrada.", problemDetailsService.ContextoCapturado.ProblemDetails.Detail);
        Assert.Equal("RECURSO.NAO_ENCONTRADO", problemDetailsService.ContextoCapturado.ProblemDetails.Extensions["codigoErro"]);
    }

    [Fact]
    public async Task TryHandleAsync_DeveRetornar401_QuandoUnauthorizedAccessException()
    {
        var problemDetailsService = new ProblemDetailsServiceFalso();
        var handler = new GlobalExceptionHandler(problemDetailsService, NullLogger<GlobalExceptionHandler>.Instance);
        var httpContext = CriarHttpContext("/api/v1/pilotos/me");
        var excecao = new UnauthorizedAccessException("Token ausente.");

        var tratado = await handler.TryHandleAsync(httpContext, excecao, CancellationToken.None);

        Assert.True(tratado);
        Assert.Equal(StatusCodes.Status401Unauthorized, httpContext.Response.StatusCode);
        Assert.NotNull(problemDetailsService.ContextoCapturado);
        Assert.Equal(StatusCodes.Status401Unauthorized, problemDetailsService.ContextoCapturado.ProblemDetails.Status);
        Assert.Equal("Não autenticado", problemDetailsService.ContextoCapturado.ProblemDetails.Title);
        Assert.Equal("AUTH.NAO_AUTENTICADO", problemDetailsService.ContextoCapturado.ProblemDetails.Extensions["codigoErro"]);
    }

    [Fact]
    public async Task TryHandleAsync_DeveRetornarFalse_QuandoInvalidOperationException()
    {
        var problemDetailsService = new ProblemDetailsServiceFalso();
        var handler = new GlobalExceptionHandler(problemDetailsService, NullLogger<GlobalExceptionHandler>.Instance);
        var httpContext = CriarHttpContext("/api/v1/rotas");

        var tratado = await handler.TryHandleAsync(
            httpContext,
            new InvalidOperationException("Falha interna do framework."),
            CancellationToken.None);

        Assert.False(tratado);
        Assert.Null(problemDetailsService.ContextoCapturado);
    }

    [Fact]
    public async Task TryHandleAsync_DeveRetornarFalse_QuandoArgumentException()
    {
        var problemDetailsService = new ProblemDetailsServiceFalso();
        var handler = new GlobalExceptionHandler(problemDetailsService, NullLogger<GlobalExceptionHandler>.Instance);
        var httpContext = CriarHttpContext("/api/v1/rotas");

        var tratado = await handler.TryHandleAsync(
            httpContext,
            new ArgumentException("Argumento interno inválido."),
            CancellationToken.None);

        Assert.False(tratado);
        Assert.Null(problemDetailsService.ContextoCapturado);
    }

    private static DefaultHttpContext CriarHttpContext(string caminho)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = caminho;
        return context;
    }

    private sealed class ProblemDetailsServiceFalso : IProblemDetailsService
    {
        public ProblemDetailsContext? ContextoCapturado { get; private set; }

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            ContextoCapturado = context;
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            ContextoCapturado = context;
            return ValueTask.FromResult(true);
        }
    }
}
