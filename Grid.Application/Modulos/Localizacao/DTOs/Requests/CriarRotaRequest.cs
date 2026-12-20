namespace Grid.Application.Modulos.Localizacao.DTOs.Requests;

/// <summary>Requisição para cadastrar uma nova rota cronometrada pública ou privada.</summary>
public sealed record CriarRotaRequest(
    string Nome,
    string? Descricao,
    PontoCoordenadaRequest PontoLargada,
    PontoCoordenadaRequest PontoChegada,
    IReadOnlyList<PontoCoordenadaRequest>? PontosIntermediarios = null,
    string? NomeLocalLargada = null,
    string? NomeLocalChegada = null,
    string? Cidade = null,
    string? Estado = null,
    bool Publica = true);
