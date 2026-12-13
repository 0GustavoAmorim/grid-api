using Grid.Application.Modulos.Localizacao.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Controllers;

/// <summary>Endpoints de consulta de rotas cronometradas públicas.</summary>
[ApiController]
[Route("api/v1/rotas")]
public sealed class RotasController : ControllerBase
{
    private readonly IRotaService _rotaService;

    public RotasController(IRotaService rotaService)
    {
        _rotaService = rotaService;
    }

    /// <summary>Lista todas as rotas públicas disponíveis, priorizando rotas oficiais.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RotaResumoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RotaResumoResponse>>> ListarPublicasAsync(
        CancellationToken cancellationToken)
    {
        var rotas = await _rotaService.ListarPublicasAsync(cancellationToken);
        return Ok(rotas);
    }

    /// <summary>Obtém os detalhes completos de uma rota pública pelo seu identificador.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<RotaDetalheResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RotaDetalheResponse>> ObterPorIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var rota = await _rotaService.ObterPorIdAsync(id, cancellationToken);
        return Ok(rota);
    }
}
