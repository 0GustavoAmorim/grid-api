namespace Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

/// <summary>Requisição para cadastro de novo usuário e perfil de piloto.</summary>
public sealed record CadastrarRequest(
    string Email,
    string Senha,
    string Apelido,
    string? NomeCompleto,
    string? Regiao,
    bool AceitouTermoSeguranca,
    string VersaoTermoSeguranca);
