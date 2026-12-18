using Grid.Domain.Modulos.Corrida.Entidades;

namespace Grid.Domain.Modulos.Corrida.Repositorios;

/// <summary>Contrato de persistência e consulta de tentativas de rota cronometradas.</summary>
public interface ITentativaRepository
{
    /// <summary>Persiste uma nova tentativa de rota com seus pontos de telemetria.</summary>
    Task AdicionarAsync(TentativaRota tentativa, CancellationToken cancellationToken);

    /// <summary>Obtém uma tentativa de rota pelo identificador único com seus pontos de telemetria, ou nulo caso não exista.</summary>
    Task<TentativaRota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
}
