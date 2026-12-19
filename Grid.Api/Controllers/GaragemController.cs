using FluentValidation;
using FluentValidation.Results;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Controllers;

/// <summary>Endpoints da garagem virtual do piloto e simulador de classe competitiva.</summary>
[ApiController]
[Authorize]
[Route("api/v1/garagem")]
public sealed class GaragemController : ControllerBase
{
    private readonly IGaragemService _garagemService;
    private readonly IValidator<CadastrarCarroRequest> _cadastrarValidator;
    private readonly IValidator<AtualizarCarroRequest> _atualizarValidator;
    private readonly IValidator<SimularClasseCarroRequest> _simularValidator;

    public GaragemController(
        IGaragemService garagemService,
        IValidator<CadastrarCarroRequest> cadastrarValidator,
        IValidator<AtualizarCarroRequest> atualizarValidator,
        IValidator<SimularClasseCarroRequest> simularValidator)
    {
        _garagemService = garagemService;
        _cadastrarValidator = cadastrarValidator;
        _atualizarValidator = atualizarValidator;
        _simularValidator = simularValidator;
    }

    /// <summary>Lista os carros ativos da garagem do piloto autenticado.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CarroResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<CarroResponse>>> ListarMeusCarrosAsync(CancellationToken cancellationToken)
    {
        var carros = await _garagemService.ListarMeusCarrosAsync(cancellationToken);
        return Ok(carros);
    }

    /// <summary>Obtém os detalhes de um carro ativo pertencente ao piloto autenticado.</summary>
    [HttpGet("{id:guid}", Name = "ObterCarroPorId")]
    [ProducesResponseType<CarroResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CarroResponse>> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var carro = await _garagemService.ObterPorIdAsync(id, cancellationToken);
        return Ok(carro);
    }

    /// <summary>Cadastra um novo carro na garagem do piloto calculando sua classe competitiva.</summary>
    [HttpPost]
    [ProducesResponseType<CarroResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CarroResponse>> CadastrarAsync(
        [FromBody] CadastrarCarroRequest request,
        CancellationToken cancellationToken)
    {
        var validacao = await _cadastrarValidator.ValidateAsync(request, cancellationToken);
        if (!validacao.IsValid)
            return RetornarErroValidacao(validacao);

        var carro = await _garagemService.CadastrarAsync(request, cancellationToken);
        return CreatedAtRoute("ObterCarroPorId", new { id = carro.Id }, carro);
    }

    /// <summary>Atualiza as especificações de um carro do piloto recalculando sua classe.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<CarroResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CarroResponse>> AtualizarAsync(
        Guid id,
        [FromBody] AtualizarCarroRequest request,
        CancellationToken cancellationToken)
    {
        var validacao = await _atualizarValidator.ValidateAsync(request, cancellationToken);
        if (!validacao.IsValid)
            return RetornarErroValidacao(validacao);

        var carro = await _garagemService.AtualizarAsync(id, request, cancellationToken);
        return Ok(carro);
    }

    /// <summary>Define o carro informado como veículo principal do piloto.</summary>
    [HttpPatch("{id:guid}/principal")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DefinirPrincipalAsync(Guid id, CancellationToken cancellationToken)
    {
        await _garagemService.DefinirPrincipalAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Remove logicamente um carro da garagem do piloto.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoverAsync(Guid id, CancellationToken cancellationToken)
    {
        await _garagemService.RemoverAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Simula a relação peso/potência e classe competitiva (D a S).</summary>
    [HttpPost("simular-classe")]
    [ProducesResponseType<SimulacaoClasseCarroResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SimulacaoClasseCarroResponse>> SimularClasseAsync(
        [FromBody] SimularClasseCarroRequest request,
        CancellationToken cancellationToken)
    {
        var validacao = await _simularValidator.ValidateAsync(request, cancellationToken);
        if (!validacao.IsValid)
            return RetornarErroValidacao(validacao);

        var simulacao = _garagemService.SimularClasse(request);
        return Ok(simulacao);
    }

    private ActionResult RetornarErroValidacao(ValidationResult validacao)
    {
        foreach (var erro in validacao.Errors)
        {
            ModelState.AddModelError(erro.PropertyName, erro.ErrorMessage);
        }

        return ValidationProblem(ModelState);
    }
}
