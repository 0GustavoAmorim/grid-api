using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Modulos.Corrida.DTOs.Responses;
using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.Corrida.Interfaces;

/// <summary>Contrato de serviço para consulta de ranking e líder (recordista) de uma rota.</summary>
public interface IRankingRotaService
{
    /// <summary>Obtém o ranking paginado de melhores tempos verificados por piloto em uma rota, opcionalmente filtrado por classe.</summary>
    Task<ListaPaginadaResponse<ItemRankingRotaResponse>> ObterRankingAsync(
        Guid rotaId,
        int pagina,
        int tamanhoPagina,
        ClasseCarro? classe,
        CancellationToken cancellationToken);

    /// <summary>Obtém o líder atual (melhor tempo verificado) de uma rota, opcionalmente filtrado por classe.</summary>
    Task<LiderRotaResponse> ObterLiderAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken);

    /// <summary>Obtém as top 3 melhores tentativas verificadas do piloto autenticado e o delta para o líder.</summary>
    Task<MinhasMelhoresTentativasResponse> ObterMinhasMelhoresTentativasAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken);

    /// <summary>Obtém a referência telemétrica (Ghost Delta) do líder atual da rota.</summary>
    Task<ReferenciaLiderRotaResponse> ObterReferenciaLiderAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken);
}
