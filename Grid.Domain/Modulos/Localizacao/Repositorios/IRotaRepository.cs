using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;

namespace Grid.Domain.Modulos.Localizacao.Repositorios;

/// <summary>Contrato de persistência e consulta de rotas cronometradas.</summary>
public interface IRotaRepository
{
    /// <summary>Lista as rotas visíveis (públicas e privadas do piloto autenticado) de forma paginada, opcionalmente filtradas por proximidade geográfica da largada.</summary>
    Task<ResultadoPaginado<RotaResumoLeitura>> ListarVisiveisAsync(
        int pagina,
        int tamanhoPagina,
        FiltroRotasProximas? filtroProximidade,
        Guid? pilotoId,
        CancellationToken cancellationToken);

    /// <summary>Obtém uma rota pelo seu identificador único, ou nulo caso não exista.</summary>
    Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Verifica se já existe rota duplicada com largada e chegada dentro da tolerância em metros.</summary>
    Task<bool> ExisteDuplicadaAsync(
        double latitudeLargada,
        double longitudeLargada,
        double latitudeChegada,
        double longitudeChegada,
        double toleranciaMetros,
        bool novaRotaPublica,
        Guid pilotoCriadorId,
        CancellationToken cancellationToken);

    /// <summary>Persiste uma nova rota no banco de dados.</summary>
    Task AdicionarAsync(Rota rota, CancellationToken cancellationToken);
}
