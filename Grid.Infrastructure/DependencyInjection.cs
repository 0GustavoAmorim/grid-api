using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Infrastructure.Modulos.Corrida.Configuracoes;
using Grid.Infrastructure.Modulos.Corrida.Servicos;
using Grid.Infrastructure.Modulos.Localizacao.Configuracoes;
using Grid.Infrastructure.Modulos.Localizacao.Servicos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Grid.Infrastructure;

/// <summary>Extensões de registro de dependências da camada de infraestrutura.</summary>
public static class DependencyInjection
{
    /// <summary>Registra as opções e o cliente HTTP de roteamento viário (OSRM).</summary>
    public static IServiceCollection AdicionarInfraestruturaRoteamento(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<RoteamentoOpcoes>(configuration.GetSection(RoteamentoOpcoes.Secao));

        services.AddHttpClient<IServicoRoteamento, OsrmRoteamentoService>((serviceProvider, client) =>
        {
            var opcoes = serviceProvider.GetRequiredService<IOptions<RoteamentoOpcoes>>().Value;
            client.BaseAddress = new Uri(opcoes.UrlBase.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(opcoes.TimeoutSegundos);
        });

        return services;
    }

    /// <summary>Registra as opções e o serviço de cache Redis ZSET do ranking (com fallback nulo quando desabilitado).</summary>
    public static IServiceCollection AdicionarInfraestruturaCacheRanking(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var secao = configuration.GetSection(CacheRankingOpcoes.Secao);
        services.Configure<CacheRankingOpcoes>(secao);

        var opcoes = secao.Get<CacheRankingOpcoes>() ?? new CacheRankingOpcoes();

        if (opcoes.Habilitado && !string.IsNullOrWhiteSpace(opcoes.ConnectionString))
        {
            var configuracaoRedis = ConfigurationOptions.Parse(opcoes.ConnectionString);
            configuracaoRedis.AbortOnConnectFail = false;
            configuracaoRedis.ConnectTimeout = 1000;
            configuracaoRedis.SyncTimeout = 1000;

            services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(configuracaoRedis));
            services.AddSingleton<ICacheRankingRota, RedisCacheRankingRotaService>();
        }
        else
        {
            services.AddSingleton<ICacheRankingRota, CacheRankingRotaNulo>();
        }

        return services;
    }
}
