using Grid.Application.Modulos.Corrida.DTOs.Requests;
using Grid.Application.Modulos.Corrida.Modelos;

namespace Grid.Application.Modulos.Corrida.Interfaces;

/// <summary>Contrato para cálculo de tempo, distâncias e velocidades de uma tentativa de rota.</summary>
public interface ICalculoMetricasTentativaService
{
    /// <summary>Calcula as métricas cronometradas a partir do trecho entre largada e chegada.</summary>
    MetricasTentativaCalculadas Calcular(IReadOnlyList<PontoTelemetriaRequest> pontosTrecho);
}
