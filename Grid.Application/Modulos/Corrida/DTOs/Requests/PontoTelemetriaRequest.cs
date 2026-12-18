namespace Grid.Application.Modulos.Corrida.DTOs.Requests;

/// <summary>Ponto de telemetria GPS capturado durante uma tentativa de rota.</summary>
public sealed record PontoTelemetriaRequest(
    int Sequencia,
    double Longitude,
    double Latitude,
    double VelocidadeKmh,
    double DirecaoGraus,
    double? AltitudeMetros,
    double? PrecisaoHorizontalMetros,
    DateTimeOffset RegistradoEm);
