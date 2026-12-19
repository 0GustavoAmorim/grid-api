using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Infrastructure.Modulos.Localizacao.Configuracoes;
using Grid.Infrastructure.Modulos.Localizacao.Servicos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
}
