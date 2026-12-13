using Grid.Domain.Modulos.Localizacao.Entidades;

namespace Grid.Domain.Modulos.Localizacao.Repositorios;

/// <summary>Contrato de persistência e consulta de rotas cronometradas.</summary>
public interface IRotaRepository
{
    /// <summary>Lista todas as rotas públicas ordenadas por oficiais primeiro e depois por nome.</summary>
    Task<IReadOnlyList<Rota>> ListarPublicasAsync(CancellationToken cancellationToken);

    /// <summary>Obtém uma rota pelo seu identificador único, ou nulo caso não exista.</summary>
    Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
}
