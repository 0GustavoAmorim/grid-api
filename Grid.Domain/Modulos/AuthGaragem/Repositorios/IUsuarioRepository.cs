using Grid.Domain.Modulos.AuthGaragem.Entidades;

namespace Grid.Domain.Modulos.AuthGaragem.Repositorios;

/// <summary>Contrato de persistência e consulta de usuários.</summary>
public interface IUsuarioRepository
{
    /// <summary>Obtém um usuário pelo e-mail normalizado, ou nulo caso não exista.</summary>
    Task<Usuario?> ObterPorEmailNormalizadoAsync(string emailNormalizado, CancellationToken cancellationToken);

    /// <summary>Obtém um usuário pelo identificador único, ou nulo caso não exista.</summary>
    Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Verifica se já existe usuário cadastrado com o e-mail normalizado informado.</summary>
    Task<bool> ExisteEmailAsync(string emailNormalizado, CancellationToken cancellationToken);

    /// <summary>Persiste um novo usuário.</summary>
    Task AdicionarAsync(Usuario usuario, CancellationToken cancellationToken);

    /// <summary>Atualiza os dados de um usuário existente.</summary>
    Task AtualizarAsync(Usuario usuario, CancellationToken cancellationToken);
}
