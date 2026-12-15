namespace Grid.Application.Modulos.Corrida.DTOs.Responses;

/// <summary>Ponto de telemetria GPS registrado em uma tentativa de rota.</summary>
public sealed record PontoTelemetriaResponse(
    int Sequencia,
    double Longitude,
    double Latitude,
    double VelocidadeKmh,
    double DirecaoGraus,
    double? AltitudeMetros,
    double? PrecisaoHorizontalMetros,
    DateTimeOffset RegistradoEm);
