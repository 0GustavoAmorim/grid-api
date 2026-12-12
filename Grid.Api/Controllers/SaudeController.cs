using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Controllers;

/// <summary>Resposta do endpoint de verificação de saúde da API GRID.</summary>
public sealed record StatusSaudeResponse(
    string Servico,
    string Status,
    DateTimeOffset HorarioUtc);

/// <summary>Endpoint de monitoramento e verificação de disponibilidade da API.</summary>
[ApiController]
[Route("api/v1/saude")]
public sealed class SaudeController : ControllerBase
{
    /// <summary>Retorna o status atual de disponibilidade da API GRID.</summary>
    [HttpGet]
    [HttpGet("/health")]
    [ProducesResponseType<StatusSaudeResponse>(StatusCodes.Status200OK)]
    public ActionResult<StatusSaudeResponse> ObterStatus()
    {
        return Ok(new StatusSaudeResponse(
            Servico: "Grid.Api",
            Status: "Saudavel",
            HorarioUtc: DateTimeOffset.UtcNow));
    }
}
