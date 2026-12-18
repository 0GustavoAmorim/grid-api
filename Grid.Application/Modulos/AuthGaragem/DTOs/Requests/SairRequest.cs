namespace Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

/// <summary>Requisição para encerrar a sessão e revogar o refresh token informado.</summary>
public sealed record SairRequest(
    string RefreshToken);
