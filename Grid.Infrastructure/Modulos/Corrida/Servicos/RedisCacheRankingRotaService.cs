using System.Text.Json;
using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Infrastructure.Modulos.Corrida.Configuracoes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Grid.Infrastructure.Modulos.Corrida.Servicos;

/// <summary>Implementação de cache de ranking de rotas usando Redis Sorted Set (ZSET) + Hash com fallback transparente.</summary>
public sealed class RedisCacheRankingRotaService : ICacheRankingRota
{
    private readonly IConnectionMultiplexer _redis;
    private readonly CacheRankingOpcoes _opcoes;
    private readonly ILogger<RedisCacheRankingRotaService> _logger;

    public RedisCacheRankingRotaService(
        IConnectionMultiplexer redis,
        IOptions<CacheRankingOpcoes> opcoes,
        ILogger<RedisCacheRankingRotaService> logger)
    {
        _redis = redis;
        _opcoes = opcoes.Value;
        _logger = logger;
    }

    public async Task<ResultadoPaginado<ItemRankingRotaLeitura>?> ObterRankingAsync(
        Guid rotaId,
        int pagina,
        int tamanhoPagina,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var escopo = ObterEscopo(classe);
        var chaveTotal = ObterChaveTotal(rotaId, escopo);
        var chaveZset = ObterChaveZset(rotaId, escopo);
        var chaveDetalhes = ObterChaveDetalhes(rotaId, escopo);

        try
        {
            var db = _redis.GetDatabase();
            var valorTotal = await db.StringGetAsync(chaveTotal);
            if (valorTotal.IsNullOrEmpty || !int.TryParse(valorTotal.ToString(), out var totalItens))
            {
                return null;
            }

            if (totalItens == 0)
            {
                return new ResultadoPaginado<ItemRankingRotaLeitura>(
                    Array.Empty<ItemRankingRotaLeitura>(),
                    pagina,
                    tamanhoPagina,
                    0);
            }

            var offset = (pagina - 1) * tamanhoPagina;
            if (offset >= totalItens)
            {
                return new ResultadoPaginado<ItemRankingRotaLeitura>(
                    Array.Empty<ItemRankingRotaLeitura>(),
                    pagina,
                    tamanhoPagina,
                    totalItens);
            }

            if (offset + tamanhoPagina > _opcoes.LimiteMaximoItensCache
                && totalItens > _opcoes.LimiteMaximoItensCache)
            {
                return null;
            }

            if (!await db.KeyExistsAsync(chaveZset))
            {
                return null;
            }

            var membros = await db.SortedSetRangeByRankAsync(chaveZset, offset, offset + tamanhoPagina - 1);
            if (membros.Length == 0)
            {
                return null;
            }

            var valoresDetalhes = await db.HashGetAsync(chaveDetalhes, membros);
            var itens = new List<ItemRankingRotaLeitura>(membros.Length);

            for (var i = 0; i < valoresDetalhes.Length; i++)
            {
                if (valoresDetalhes[i].IsNullOrEmpty)
                {
                    return null;
                }

                var item = JsonSerializer.Deserialize<ItemRankingRotaLeitura>(valoresDetalhes[i].ToString());
                if (item is null)
                {
                    return null;
                }

                itens.Add(new ItemRankingRotaLeitura(
                    offset + i + 1,
                    item.TentativaId,
                    item.PilotoId,
                    item.ApelidoPiloto,
                    item.TempoTotal,
                    item.VelocidadeMediaKmh,
                    item.VelocidadeMaximaKmh,
                    item.ZeroACemSegundos,
                    item.RegistradaEm,
                    item.ClasseCarro,
                    item.ModeloCarro));
            }

            return new ResultadoPaginado<ItemRankingRotaLeitura>(itens, pagina, tamanhoPagina, totalItens);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            _logger.LogWarning(ex, "Falha ao ler ranking da rota {RotaId} no Redis; usando fallback PostgreSQL.", rotaId);
            return null;
        }
    }

    public async Task<ItemRankingRotaLeitura?> ObterLiderAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var escopo = ObterEscopo(classe);
        var chaveZset = ObterChaveZset(rotaId, escopo);
        var chaveDetalhes = ObterChaveDetalhes(rotaId, escopo);

        try
        {
            var db = _redis.GetDatabase();
            var membros = await db.SortedSetRangeByRankAsync(chaveZset, 0, 0);
            if (membros.Length == 0)
            {
                return null;
            }

            var valorDetalhe = await db.HashGetAsync(chaveDetalhes, membros[0]);
            if (valorDetalhe.IsNullOrEmpty)
            {
                return null;
            }

            var item = JsonSerializer.Deserialize<ItemRankingRotaLeitura>(valorDetalhe.ToString());
            if (item is null)
            {
                return null;
            }

            return new ItemRankingRotaLeitura(
                1,
                item.TentativaId,
                item.PilotoId,
                item.ApelidoPiloto,
                item.TempoTotal,
                item.VelocidadeMediaKmh,
                item.VelocidadeMaximaKmh,
                item.ZeroACemSegundos,
                item.RegistradaEm,
                item.ClasseCarro,
                item.ModeloCarro);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            _logger.LogWarning(ex, "Falha ao ler líder da rota {RotaId} no Redis; usando fallback PostgreSQL.", rotaId);
            return null;
        }
    }

    public async Task SalvarRankingAsync(
        Guid rotaId,
        ClasseCarro? classe,
        IReadOnlyList<ItemRankingRotaLeitura> itens,
        int totalItens,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var escopo = ObterEscopo(classe);
        var chaveZset = ObterChaveZset(rotaId, escopo);
        var chaveDetalhes = ObterChaveDetalhes(rotaId, escopo);
        var chaveTotal = ObterChaveTotal(rotaId, escopo);
        var ttl = TimeSpan.FromMinutes(_opcoes.TempoExpiracaoMinutos);

        try
        {
            var db = _redis.GetDatabase();
            await db.KeyDeleteAsync([chaveZset, chaveDetalhes, chaveTotal]);

            if (itens.Count > 0)
            {
                var entradasZset = itens
                    .Select(item => new SortedSetEntry(item.PilotoId.ToString(), item.TempoTotal.TotalSeconds))
                    .ToArray();

                var entradasHash = itens
                    .Select(item => new HashEntry(item.PilotoId.ToString(), JsonSerializer.Serialize(item)))
                    .ToArray();

                await db.SortedSetAddAsync(chaveZset, entradasZset);
                await db.HashSetAsync(chaveDetalhes, entradasHash);
                await db.KeyExpireAsync(chaveZset, ttl);
                await db.KeyExpireAsync(chaveDetalhes, ttl);
            }

            await db.StringSetAsync(chaveTotal, totalItens, ttl);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            _logger.LogWarning(ex, "Falha ao gravar ranking da rota {RotaId} no Redis; operação ignorada.", rotaId);
        }
    }

    public async Task InvalidarRotaAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var db = _redis.GetDatabase();
            var chaves = new List<RedisKey>(6)
            {
                ObterChaveZset(rotaId, "geral"),
                ObterChaveDetalhes(rotaId, "geral"),
                ObterChaveTotal(rotaId, "geral")
            };

            if (classe.HasValue)
            {
                var escopoClasse = ObterEscopo(classe);
                chaves.Add(ObterChaveZset(rotaId, escopoClasse));
                chaves.Add(ObterChaveDetalhes(rotaId, escopoClasse));
                chaves.Add(ObterChaveTotal(rotaId, escopoClasse));
            }

            await db.KeyDeleteAsync(chaves.ToArray());
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            _logger.LogWarning(ex, "Falha ao invalidar cache da rota {RotaId} no Redis; operação ignorada.", rotaId);
        }
    }

    private static string ObterEscopo(ClasseCarro? classe)
    {
        return classe.HasValue ? $"classe:{classe.Value}" : "geral";
    }

    private static RedisKey ObterChaveZset(Guid rotaId, string escopo)
    {
        return $"grid:ranking:{rotaId}:{escopo}:zset";
    }

    private static RedisKey ObterChaveDetalhes(Guid rotaId, string escopo)
    {
        return $"grid:ranking:{rotaId}:{escopo}:detalhes";
    }

    private static RedisKey ObterChaveTotal(Guid rotaId, string escopo)
    {
        return $"grid:ranking:{rotaId}:{escopo}:total";
    }
}
