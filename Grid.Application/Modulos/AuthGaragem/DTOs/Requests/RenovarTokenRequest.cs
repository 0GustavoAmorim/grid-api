namespace Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

/// <summary>Requisição para renovação de tokens utilizando o refresh token vigente.</summary>
public sealed record RenovarTokenRequest(
    string RefreshToken);
