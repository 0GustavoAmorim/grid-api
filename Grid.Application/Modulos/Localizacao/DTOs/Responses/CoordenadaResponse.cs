namespace Grid.Application.Modulos.Localizacao.DTOs.Responses;

/// <summary>Representa uma coordenada geográfica no padrão WGS 84 (longitude e latitude).</summary>
public sealed record CoordenadaResponse(
    double Longitude,
    double Latitude);
