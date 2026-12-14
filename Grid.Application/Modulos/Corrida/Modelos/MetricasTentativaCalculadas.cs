namespace Grid.Application.Modulos.Corrida.Modelos;

/// <summary>Resultado do cálculo de métricas de desempenho de uma tentativa cronometrada.</summary>
public sealed record MetricasTentativaCalculadas(
    DateTimeOffset IniciadaEm,
    DateTimeOffset FinalizadaEm,
    TimeSpan TempoTotal,
    double VelocidadeMediaKmh,
    double VelocidadeMaximaKmh,
    double? ZeroACemSegundos,
    double DistanciaPercorridaMetros);
