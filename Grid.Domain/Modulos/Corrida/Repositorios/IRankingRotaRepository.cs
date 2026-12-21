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

    /// <summary>Obtém as melhores tentativas verificadas de um piloto na rota informada, opcionalmente filtradas por classe.</summary>
    Task<IReadOnlyList<MelhorTentativaPilotoLeitura>> ObterMelhoresTentativasPilotoAsync(
        Guid rotaId,
        Guid pilotoId,
        ClasseCarro? classe,
        int limite,
        CancellationToken cancellationToken);

    /// <summary>Obtém os pontos de telemetria ordenados de uma tentativa para comparação de ghost delta.</summary>
    Task<IReadOnlyList<PontoTelemetriaLeitura>> ObterPontosTelemetriaTentativaAsync(
        Guid tentativaId,
        CancellationToken cancellationToken);

    /// <summary>Obtém o ranking completo até o limite máximo para aquecimento de cache Redis.</summary>
    Task<IReadOnlyList<ItemRankingRotaLeitura>> ObterRankingCompletoParaCacheAsync(
        Guid rotaId,
        ClasseCarro? classe,
        int limiteMaximo,
        CancellationToken cancellationToken);
}
