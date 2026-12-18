using FluentValidation;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Grid.Api.Controllers;

/// <summary>Endpoints de cadastro, autenticação, rotação de refresh token e encerramento de sessão.</summary>
[ApiController]
[AllowAnonymous]
[EnableRateLimiting("auth")]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IValidator<CadastrarRequest> _cadastrarValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<RenovarTokenRequest> _renovarValidator;
    private readonly IValidator<SairRequest> _sairValidator;

    public AuthController(
        IAuthService authService,
        IValidator<CadastrarRequest> cadastrarValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<RenovarTokenRequest> renovarValidator,
        IValidator<SairRequest> sairValidator)
    {
        _authService = authService;
        _cadastrarValidator = cadastrarValidator;
        _loginValidator = loginValidator;
        _renovarValidator = renovarValidator;
        _sairValidator = sairValidator;
    }

    /// <summary>Cadastra um novo usuário e perfil de piloto com aceite do Termo de Segurança.</summary>
    [HttpPost("cadastrar")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> CadastrarAsync(
        [FromBody] CadastrarRequest request,
        CancellationToken cancellationToken)
    {
        var validacao = await _cadastrarValidator.ValidateAsync(request, cancellationToken);
        if (!validacao.IsValid)
            return RetornarErroValidacao(validacao);

        var dispositivo = Request.Headers.UserAgent.FirstOrDefault();
        var resposta = await _authService.CadastrarAsync(request, dispositivo, cancellationToken);
        return Created("/api/v1/pilotos/eu", resposta);
    }

    /// <summary>Autentica o usuário por e-mail e senha emitindo JWT e refresh token.</summary>
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> LoginAsync(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var validacao = await _loginValidator.ValidateAsync(request, cancellationToken);
        if (!validacao.IsValid)
            return RetornarErroValidacao(validacao);

        var dispositivo = Request.Headers.UserAgent.FirstOrDefault();
        var resposta = await _authService.LoginAsync(request, dispositivo, cancellationToken);
        return Ok(resposta);
    }

    /// <summary>Renova o par de tokens rotacionando o refresh token vigente.</summary>
    [HttpPost("renovar")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> RenovarAsync(
        [FromBody] RenovarTokenRequest request,
        CancellationToken cancellationToken)
    {
        var validacao = await _renovarValidator.ValidateAsync(request, cancellationToken);
        if (!validacao.IsValid)
            return RetornarErroValidacao(validacao);

        var dispositivo = Request.Headers.UserAgent.FirstOrDefault();
        var resposta = await _authService.RenovarAsync(request, dispositivo, cancellationToken);
        return Ok(resposta);
    }

    /// <summary>Revoga o refresh token informado encerrando a sessão.</summary>
    [HttpPost("sair")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<HttpValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> SairAsync(
        [FromBody] SairRequest request,
        CancellationToken cancellationToken)
    {
        var validacao = await _sairValidator.ValidateAsync(request, cancellationToken);
        if (!validacao.IsValid)
            return RetornarErroValidacao(validacao);

        await _authService.SairAsync(request, cancellationToken);
        return NoContent();
    }

    private ActionResult RetornarErroValidacao(FluentValidation.Results.ValidationResult validacao)
    {
        foreach (var erro in validacao.Errors)
        {
            ModelState.AddModelError(erro.PropertyName, erro.ErrorMessage);
        }

        return ValidationProblem(ModelState);
    }
}
