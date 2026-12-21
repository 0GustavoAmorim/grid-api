namespace Grid.Domain.Modulos.Corrida.Projecoes;

/// <summary>Projeção de leitura com os dados espaciais e temporais de um ponto de telemetria de uma tentativa.</summary>
public sealed record PontoTelemetriaLeitura(
    int Ordem,
    double Latitude,
    double Longitude,
    DateTimeOffset Timestamp,
    double VelocidadeKmh);
