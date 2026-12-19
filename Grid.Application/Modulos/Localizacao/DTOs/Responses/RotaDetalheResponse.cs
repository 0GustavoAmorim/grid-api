namespace Grid.Application.Modulos.Localizacao.DTOs.Responses;

/// <summary>Representa os dados completos de uma rota cronometrada, incluindo o trajeto e raios de detecção.</summary>
public sealed record RotaDetalheResponse(
    Guid Id,
    string Nome,
    string? Descricao,
    decimal DistanciaMetros,
    CoordenadaResponse PontoLargada,
    CoordenadaResponse PontoChegada,
    string? NomeLocalLargada,
    string? NomeLocalChegada,
    IReadOnlyList<CoordenadaResponse> Trajeto,
    double RaioLargadaMetros,
    double RaioChegadaMetros,
    double ToleranciaDesvioMetros,
    bool Oficial,
    string? Cidade,
    string? Estado,
    DateTimeOffset CriadoEm,
    bool Publica = true,
    Guid? CriadoPorPilotoId = null);
