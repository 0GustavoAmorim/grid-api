using Grid.Domain.Modulos.AuthGaragem.Entidades;

namespace Grid.Domain.Modulos.AuthGaragem.Repositorios;

/// <summary>Contrato de persistência e consulta de carros da garagem virtual.</summary>
public interface ICarroRepository
{
    /// <summary>Lista os carros ativos do piloto ordenados pelo principal primeiro e depois por data de criação.</summary>
    Task<IReadOnlyList<Carro>> ListarAtivosPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken);

    /// <summary>Obtém um carro pelo identificador único, ou nulo caso não exista.</summary>
    Task<Carro?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Obtém o carro principal ativo do piloto, ou nulo caso não haja.</summary>
    Task<Carro?> ObterPrincipalPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken);

    /// <summary>Persiste um novo carro na garagem.</summary>
    Task AdicionarAsync(Carro carro, CancellationToken cancellationToken);

    /// <summary>Atualiza os dados de um carro existente.</summary>
    Task AtualizarAsync(Carro carro, CancellationToken cancellationToken);

    /// <summary>Desmarca todos os carros principais ativos do piloto informado.</summary>
    Task DesmarcarPrincipaisPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken);
}
