namespace Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

/// <summary>Requisição de autenticação por e-mail e senha.</summary>
public sealed record LoginRequest(
    string Email,
    string Senha);
