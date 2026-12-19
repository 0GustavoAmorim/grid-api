using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;

namespace Grid.Domain.Modulos.Localizacao.Repositorios;

/// <summary>Contrato de persistência e consulta de rotas cronometradas.</summary>
public interface IRotaRepository
{
    /// <summary>Lista as rotas públicas de forma paginada, opcionalmente filtradas por proximidade geográfica da largada.</summary>
    Task<ResultadoPaginado<RotaResumoLeitura>> ListarPublicasAsync(
        int pagina,
        int tamanhoPagina,
        FiltroRotasProximas? filtroProximidade,
        CancellationToken cancellationToken);

    /// <summary>Obtém uma rota pelo seu identificador único, ou nulo caso não exista.</summary>
    Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
}
