using Grid.Application.Modulos.Corrida.DTOs.Requests;
using Grid.Application.Modulos.Corrida.DTOs.Responses;

namespace Grid.Application.Modulos.Corrida.Interfaces;

/// <summary>Contrato de serviço para registro e consulta de tentativas de rota cronometradas.</summary>
public interface ITentativaService
{
    /// <summary>Registra uma nova tentativa de rota após validar cercas de largada/chegada e calcular métricas.</summary>
    Task<TentativaResponse> RegistrarTentativaAsync(
        Guid rotaId,
        RegistrarTentativaRequest request,
        CancellationToken cancellationToken);

    /// <summary>Obtém os detalhes de uma tentativa de rota pelo seu identificador.</summary>
    Task<TentativaDetalheResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
}
