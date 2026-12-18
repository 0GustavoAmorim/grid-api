using FluentValidation;
using Grid.Application.Modulos.Corrida.DTOs.Requests;
using Grid.Application.Modulos.Corrida.DTOs.Responses;
using Grid.Application.Modulos.Corrida.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Controllers;

/// <summary>Endpoints para registro e consulta de tentativas cronometradas de rotas.</summary>
[ApiController]
[Route("api/v1")]
public sealed class TentativasController : ControllerBase
{
    private readonly ITentativaService _tentativaService;
    private readonly IValidator<RegistrarTentativaRequest> _validador;

    public TentativasController(
        ITentativaService tentativaService,
        IValidator<RegistrarTentativaRequest> validador)
    {
        _tentativaService = tentativaService;
        _validador = validador;
    }

    /// <summary>Registra uma nova tentativa cronometrada em uma rota a partir dos pontos de telemetria GPS.</summary>
    [HttpPost("rotas/{rotaId:guid}/tentativas")]
    [ProducesResponseType<TentativaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TentativaResponse>> RegistrarTentativaAsync(
        Guid rotaId,
        [FromBody] RegistrarTentativaRequest request,
        CancellationToken cancellationToken)
    {
        var validacao = await _validador.ValidateAsync(request, cancellationToken);
        if (!validacao.IsValid)
        {
            foreach (var erro in validacao.Errors)
            {
                ModelState.AddModelError(erro.PropertyName, erro.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }

        var tentativa = await _tentativaService.RegistrarTentativaAsync(rotaId, request, cancellationToken);
        return CreatedAtRoute("ObterTentativaPorId", new { id = tentativa.Id }, tentativa);
    }

    /// <summary>Obtém os detalhes de uma tentativa registrada pelo seu identificador.</summary>
    [HttpGet("tentativas/{id:guid}", Name = "ObterTentativaPorId")]
    [ProducesResponseType<TentativaDetalheResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TentativaDetalheResponse>> ObterPorIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var tentativa = await _tentativaService.ObterPorIdAsync(id, cancellationToken);
        return Ok(tentativa);
    }
}
