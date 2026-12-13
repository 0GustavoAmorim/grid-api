namespace Grid.Application.Modulos.Localizacao.DTOs;

/// <summary>Representa uma coordenada geográfica no padrão WGS 84 (longitude e latitude).</summary>
public sealed record CoordenadaResponse(
    double Longitude,
    double Latitude);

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
    DateTimeOffset CriadoEm);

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
    DateTimeOffset CriadoEm);
