using FluentValidation;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Controllers;

/// <summary>Endpoints autenticados para consulta do perfil do piloto e aceite do Termo de Segurança.</summary>
[ApiController]
[Route("api/v1/pilotos")]
public sealed class PilotosController : ControllerBase
{
    private readonly IPilotoService _pilotoService;
    private readonly IValidator<AceitarTermoSegurancaRequest> _termoValidator;

    public PilotosController(
        IPilotoService pilotoService,
        IValidator<AceitarTermoSegurancaRequest> termoValidator)
    {
        _pilotoService = pilotoService;
        _termoValidator = termoValidator;
    }

    /// <summary>Retorna os dados do piloto autenticado no token JWT atual.</summary>
    [HttpGet("eu")]
    [ProducesResponseType<PilotoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PilotoResponse>> ObterPerfilAtualAsync(CancellationToken cancellationToken)
    {
        var piloto = await _pilotoService.ObterPerfilAtualAsync(cancellationToken);
        return Ok(piloto);
    }

    /// <summary>Registra o aceite explícito da versão vigente do Termo de Segurança.</summary>
    [HttpPost("eu/termo-seguranca")]
    [ProducesResponseType<PilotoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PilotoResponse>> AceitarTermoSegurancaAsync(
        [FromBody] AceitarTermoSegurancaRequest request,
        CancellationToken cancellationToken)
    {
        var validacao = await _termoValidator.ValidateAsync(request, cancellationToken);
        if (!validacao.IsValid)
        {
            foreach (var erro in validacao.Errors)
            {
                ModelState.AddModelError(erro.PropertyName, erro.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }

        var piloto = await _pilotoService.AceitarTermoSegurancaAsync(request, cancellationToken);
        return Ok(piloto);
    }
}
