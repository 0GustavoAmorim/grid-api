using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Modulos.Corrida.DTOs.Responses;
using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Controllers;

/// <summary>Endpoints de consulta de ranking, líder (recordista) e melhores tentativas do piloto em rotas cronometradas.</summary>
[ApiController]
[Authorize]
[Route("api/v1/rotas/{rotaId:guid}")]
public sealed class RankingRotaController : ControllerBase
{
    private readonly IRankingRotaService _rankingRotaService;

    public RankingRotaController(IRankingRotaService rankingRotaService)
    {
        _rankingRotaService = rankingRotaService;
    }

    /// <summary>Obtém o ranking paginado com o melhor tempo verificado de cada piloto na rota.</summary>
    [HttpGet("ranking")]
    [ProducesResponseType<ListaPaginadaResponse<ItemRankingRotaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ListaPaginadaResponse<ItemRankingRotaResponse>>> ObterRankingAsync(
        Guid rotaId,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanhoPagina = 20,
        [FromQuery] ClasseCarro? classe = null,
        CancellationToken cancellationToken = default)
    {
        var ranking = await _rankingRotaService.ObterRankingAsync(rotaId, pagina, tamanhoPagina, classe, cancellationToken);
        return Ok(ranking);
    }

    /// <summary>Obtém o líder atual (melhor tempo verificado) da rota.</summary>
    [HttpGet("lider")]
    [ProducesResponseType<LiderRotaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LiderRotaResponse>> ObterLiderAsync(
        Guid rotaId,
        [FromQuery] ClasseCarro? classe = null,
        CancellationToken cancellationToken = default)
    {
        var lider = await _rankingRotaService.ObterLiderAsync(rotaId, classe, cancellationToken);
        return Ok(lider);
    }

    /// <summary>Obtém as top 3 melhores tentativas verificadas do piloto autenticado e o delta para o líder.</summary>
    [HttpGet("minhas-melhores-tentativas")]
    [ProducesResponseType<MinhasMelhoresTentativasResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MinhasMelhoresTentativasResponse>> ObterMinhasMelhoresTentativasAsync(
        Guid rotaId,
        [FromQuery] ClasseCarro? classe = null,
        CancellationToken cancellationToken = default)
    {
        var resposta = await _rankingRotaService.ObterMinhasMelhoresTentativasAsync(rotaId, classe, cancellationToken);
        return Ok(resposta);
    }

    /// <summary>Obtém a referência telemétrica (Ghost Delta) do líder atual da rota.</summary>
    [HttpGet("lider/referencia")]
    [ProducesResponseType<ReferenciaLiderRotaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReferenciaLiderRotaResponse>> ObterReferenciaLiderAsync(
        Guid rotaId,
        [FromQuery] ClasseCarro? classe = null,
        CancellationToken cancellationToken = default)
    {
        var referencia = await _rankingRotaService.ObterReferenciaLiderAsync(rotaId, classe, cancellationToken);
        return Ok(referencia);
    }
}
