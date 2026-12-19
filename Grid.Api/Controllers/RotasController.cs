using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.DTOs.Requests;
using Grid.Application.Modulos.Localizacao.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Controllers;

/// <summary>Endpoints de consulta de rotas cronometradas públicas.</summary>
[ApiController]
[Authorize]
[Route("api/v1/rotas")]
public sealed class RotasController : ControllerBase
{
    private readonly IRotaService _rotaService;

    public RotasController(IRotaService rotaService)
    {
        _rotaService = rotaService;
    }

    /// <summary>Lista as rotas públicas disponíveis de forma paginada, com filtro opcional por proximidade geográfica.</summary>
    [HttpGet]
    [ProducesResponseType<ListaPaginadaResponse<RotaResumoResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ListaPaginadaResponse<RotaResumoResponse>>> ListarPublicasAsync(
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanhoPagina = 20,
        [FromQuery] double? latitude = null,
        [FromQuery] double? longitude = null,
        [FromQuery] double? raioKm = null,
        CancellationToken cancellationToken = default)
    {
        var rotas = await _rotaService.ListarPublicasAsync(
            pagina,
            tamanhoPagina,
            latitude,
            longitude,
            raioKm,
            cancellationToken);
        return Ok(rotas);
    }

    /// <summary>Obtém os detalhes completos de uma rota pública pelo seu identificador.</summary>
    [HttpGet("{id:guid}", Name = "ObterRotaPorId")]
    [ProducesResponseType<RotaDetalheResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RotaDetalheResponse>> ObterPorIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var rota = await _rotaService.ObterPorIdAsync(id, cancellationToken);
        return Ok(rota);
    }

    /// <summary>Cadastra uma nova rota cronometrada pública ou privada com validação viária.</summary>
    [HttpPost]
    [ProducesResponseType<RotaDetalheResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RotaDetalheResponse>> CriarAsync(
        [FromBody] CriarRotaRequest request,
        CancellationToken cancellationToken)
    {
        var rota = await _rotaService.CriarAsync(request, cancellationToken);
        return CreatedAtRoute("ObterRotaPorId", new { id = rota.Id }, rota);
    }
}
