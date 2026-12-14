namespace Grid.Api.DTOs.Responses;

/// <summary>Resposta do endpoint de verificação de saúde da API GRID.</summary>
public sealed record StatusSaudeResponse(
    string Servico,
    string Status,
    DateTimeOffset HorarioUtc);
