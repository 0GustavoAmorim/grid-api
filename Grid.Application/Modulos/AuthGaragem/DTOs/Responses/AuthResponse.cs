namespace Grid.Application.Modulos.AuthGaragem.DTOs.Responses;

/// <summary>Resposta de autenticação contendo tokens JWT e dados do piloto.</summary>
public sealed record AuthResponse(
    string TokenAcesso,
    DateTimeOffset TokenAcessoExpiraEm,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiraEm,
    PilotoResponse Piloto);
