namespace Grid.Application.Modulos.Corrida.DTOs.Responses;

/// <summary>Amostra da curva distância-tempo-velocidade do líder para cálculo de Ghost Delta no cliente.</summary>
public sealed record AmostraReferenciaLiderResponse(
    double DistanciaAcumuladaMetros,
    double TempoDecorridoSegundos,
    double VelocidadeKmh);
