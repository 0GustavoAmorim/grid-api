using Grid.Domain.Modulos.AuthGaragem.Entidades;

namespace Grid.Domain.Modulos.AuthGaragem.Repositorios;

/// <summary>Contrato de persistência e revogação de tokens de atualização (refresh tokens).</summary>
public interface ITokenAtualizacaoRepository
{
    /// <summary>Persiste um novo token de atualização.</summary>
    Task AdicionarAsync(TokenAtualizacao token, CancellationToken cancellationToken);

    /// <summary>Obtém um token de atualização pelo hash SHA-256, ou nulo caso não exista.</summary>
    Task<TokenAtualizacao?> ObterPorHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Atualiza um token de atualização existente (ex.: revogação e substituição na rotação).</summary>
    Task AtualizarAsync(TokenAtualizacao token, CancellationToken cancellationToken);

    /// <summary>Revoga todos os tokens ativos pertencentes à família informada em caso de detecção de reuso.</summary>
    Task RevogarFamiliaAsync(Guid familiaId, DateTimeOffset revogadoEm, CancellationToken cancellationToken);
}
