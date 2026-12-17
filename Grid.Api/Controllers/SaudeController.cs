using Grid.Api.DTOs.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Controllers;

/// <summary>Endpoint de monitoramento e verificação de disponibilidade da API.</summary>
[ApiController]
[AllowAnonymous]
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
