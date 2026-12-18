namespace Grid.Application.Modulos.AuthGaragem.Modelos;

/// <summary>Resultado da geração de um par de tokens de acesso e atualização.</summary>
public sealed record TokenAcessoGerado(
    string TokenAcesso,
    DateTimeOffset TokenAcessoExpiraEm,
    DateTimeOffset RefreshTokenExpiraEm);
