using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Modulos.Corrida.DTOs.Responses;

namespace Grid.Application.Modulos.Corrida.Interfaces;

/// <summary>Contrato de serviço para consulta de ranking e líder (recordista) de uma rota.</summary>
public interface IRankingRotaService
{
    /// <summary>Obtém o ranking paginado de melhores tempos verificados por piloto em uma rota.</summary>
    Task<ListaPaginadaResponse<ItemRankingRotaResponse>> ObterRankingAsync(
        Guid rotaId,
        int pagina,
        int tamanhoPagina,
        CancellationToken cancellationToken);

    /// <summary>Obtém o líder atual (melhor tempo verificado) de uma rota.</summary>
    Task<LiderRotaResponse> ObterLiderAsync(Guid rotaId, CancellationToken cancellationToken);
}
