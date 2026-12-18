using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;

namespace Grid.Domain.Modulos.Corrida.Repositorios;

/// <summary>Contrato de consulta analítica para ranking e liderança de rotas cronometradas.</summary>
public interface IRankingRotaRepository
{
    /// <summary>Obtém o ranking paginado das melhores tentativas verificadas por piloto na rota informada, opcionalmente filtrado por classe.</summary>
    Task<ResultadoPaginado<ItemRankingRotaLeitura>> ObterRankingAsync(
        Guid rotaId,
        int pagina,
        int tamanhoPagina,
        ClasseCarro? classe,
        CancellationToken cancellationToken);

    /// <summary>Obtém o líder atual (1º colocado) da rota informada, opcionalmente filtrado por classe, ou nulo caso não haja tentativas verificadas.</summary>
    Task<ItemRankingRotaLeitura?> ObterLiderAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken);
}
