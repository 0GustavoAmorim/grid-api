using Grid.Domain.Modulos.AuthGaragem.Entidades;

namespace Grid.Domain.Modulos.AuthGaragem.Repositorios;

/// <summary>Contrato de persistência e consulta de pilotos.</summary>
public interface IPilotoRepository
{
    /// <summary>Obtém um piloto pelo identificador único, ou nulo caso não exista.</summary>
    Task<Piloto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Obtém o perfil de piloto associado ao usuário informado, ou nulo caso não exista.</summary>
    Task<Piloto?> ObterPorUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken);

    /// <summary>Verifica se já existe piloto utilizando o apelido normalizado informado.</summary>
    Task<bool> ExisteApelidoAsync(string apelidoNormalizado, CancellationToken cancellationToken);

    /// <summary>Persiste um novo perfil de piloto.</summary>
    Task AdicionarAsync(Piloto piloto, CancellationToken cancellationToken);

    /// <summary>Atualiza os dados de um perfil de piloto existente.</summary>
    Task AtualizarAsync(Piloto piloto, CancellationToken cancellationToken);
}
