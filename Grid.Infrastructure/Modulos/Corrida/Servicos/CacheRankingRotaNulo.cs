using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;

namespace Grid.Infrastructure.Modulos.Corrida.Servicos;

/// <summary>Implementação nula (no-op) do cache de ranking quando o Redis está desabilitado ou não configurado.</summary>
public sealed class CacheRankingRotaNulo : ICacheRankingRota
{
    public Task<ResultadoPaginado<ItemRankingRotaLeitura>?> ObterRankingAsync(
        Guid rotaId,
        int pagina,
        int tamanhoPagina,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        return Task.FromResult<ResultadoPaginado<ItemRankingRotaLeitura>?>(null);
    }

    public Task<ItemRankingRotaLeitura?> ObterLiderAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        return Task.FromResult<ItemRankingRotaLeitura?>(null);
    }

    public Task SalvarRankingAsync(
        Guid rotaId,
        ClasseCarro? classe,
        IReadOnlyList<ItemRankingRotaLeitura> itens,
        int totalItens,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task InvalidarRotaAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
