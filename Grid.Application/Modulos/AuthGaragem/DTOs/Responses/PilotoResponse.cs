namespace Grid.Application.Modulos.AuthGaragem.DTOs.Responses;

/// <summary>Dados públicos do perfil do piloto autenticado.</summary>
public sealed record PilotoResponse(
    Guid Id,
    Guid UsuarioId,
    string Apelido,
    string? NomeCompleto,
    string? UrlAvatar,
    string? Regiao,
    int PontuacaoElo,
    bool AceitouTermoSeguranca,
    string? VersaoTermoSeguranca,
    DateTimeOffset? TermoSegurancaAceitoEm,
    DateTimeOffset CriadoEm);
