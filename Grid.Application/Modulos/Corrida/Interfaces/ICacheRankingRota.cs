using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;

namespace Grid.Application.Modulos.Corrida.Interfaces;

/// <summary>Contrato de cache distribuído para consultas de ranking e liderança de rotas.</summary>
public interface ICacheRankingRota
{
    /// <summary>Obtém uma página do ranking em cache, ou nulo em caso de cache miss ou indisponibilidade.</summary>
    Task<ResultadoPaginado<ItemRankingRotaLeitura>?> ObterRankingAsync(
        Guid rotaId,
        int pagina,
        int tamanhoPagina,
        ClasseCarro? classe,
        CancellationToken cancellationToken);

    /// <summary>Obtém o líder atual da rota em cache, ou nulo em caso de cache miss ou indisponibilidade.</summary>
    Task<ItemRankingRotaLeitura?> ObterLiderAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken);

    /// <summary>Armazena os itens e o total do ranking no cache com expiração configurada.</summary>
    Task SalvarRankingAsync(
        Guid rotaId,
        ClasseCarro? classe,
        IReadOnlyList<ItemRankingRotaLeitura> itens,
        int totalItens,
        CancellationToken cancellationToken);

    /// <summary>Invalida as chaves de cache da rota no escopo geral e, se informada, na classe específica.</summary>
    Task InvalidarRotaAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken);
}
