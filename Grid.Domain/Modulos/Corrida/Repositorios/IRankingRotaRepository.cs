using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.Corrida.Projecoes;

namespace Grid.Domain.Modulos.Corrida.Repositorios;

/// <summary>Contrato de consulta analítica para ranking e liderança de rotas cronometradas.</summary>
public interface IRankingRotaRepository
{
    /// <summary>Obtém o ranking paginado das melhores tentativas verificadas por piloto na rota informada.</summary>
    Task<ResultadoPaginado<ItemRankingRotaLeitura>> ObterRankingAsync(
        Guid rotaId,
        int pagina,
        int tamanhoPagina,
        CancellationToken cancellationToken);

    /// <summary>Obtém o líder atual (1º colocado) da rota informada, ou nulo caso não haja tentativas verificadas.</summary>
    Task<ItemRankingRotaLeitura?> ObterLiderAsync(Guid rotaId, CancellationToken cancellationToken);
}
