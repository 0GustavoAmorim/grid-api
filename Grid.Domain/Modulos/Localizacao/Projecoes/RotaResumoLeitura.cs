using NetTopologySuite.Geometries;

namespace Grid.Domain.Modulos.Localizacao.Projecoes;

/// <summary>Projeção de leitura leve com os dados resumidos de uma rota pública.</summary>
public sealed record RotaResumoLeitura(
    Guid Id,
    string Nome,
    decimal DistanciaMetros,
    Point PontoLargada,
    Point PontoChegada,
    string? NomeLocalLargada,
    string? NomeLocalChegada,
    bool Oficial,
    string? Cidade,
    string? Estado,
    DateTimeOffset CriadoEm,
    double? DistanciaAteLargadaMetros = null,
    bool Publica = true,
    Guid? CriadoPorPilotoId = null);
