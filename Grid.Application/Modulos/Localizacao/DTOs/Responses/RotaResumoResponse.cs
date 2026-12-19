namespace Grid.Application.Modulos.Localizacao.DTOs.Responses;

/// <summary>Representa os dados resumidos de uma rota cronometrada pública para listagem.</summary>
public sealed record RotaResumoResponse(
    Guid Id,
    string Nome,
    decimal DistanciaMetros,
    CoordenadaResponse PontoLargada,
    CoordenadaResponse PontoChegada,
    string? NomeLocalLargada,
    string? NomeLocalChegada,
    bool Oficial,
    string? Cidade,
    string? Estado,
    DateTimeOffset CriadoEm,
    double? DistanciaAteLargadaMetros = null,
    bool Publica = true,
    Guid? CriadoPorPilotoId = null);
