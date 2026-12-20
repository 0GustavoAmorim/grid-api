namespace Grid.Application.Modulos.Localizacao.DTOs.Requests;

/// <summary>Coordenada geográfica em WGS 84 (latitude e longitude).</summary>
public sealed record PontoCoordenadaRequest(
    double Latitude,
    double Longitude);
