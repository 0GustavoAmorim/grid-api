using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Modulos.AuthGaragem.Repositorios;

/// <summary>Implementação EF Core do repositório de tokens de atualização (refresh tokens).</summary>
public sealed class TokenAtualizacaoRepository : ITokenAtualizacaoRepository
{
    private readonly AppDbContext _dbContext;

    public TokenAtualizacaoRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AdicionarAsync(TokenAtualizacao token, CancellationToken cancellationToken)
    {
        _dbContext.TokensAtualizacao.Add(token);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TokenAtualizacao?> ObterPorHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        return await _dbContext.TokensAtualizacao
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
    }

    public async Task AtualizarAsync(TokenAtualizacao token, CancellationToken cancellationToken)
    {
        if (_dbContext.Entry(token).State == EntityState.Detached)
        {
            _dbContext.TokensAtualizacao.Update(token);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RevogarFamiliaAsync(Guid familiaId, DateTimeOffset revogadoEm, CancellationToken cancellationToken)
    {
        await _dbContext.TokensAtualizacao
            .Where(t => t.FamiliaId == familiaId && t.RevogadoEm == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(t => t.RevogadoEm, revogadoEm)
                    .SetProperty(t => t.AtualizadoEm, revogadoEm),
                cancellationToken);
    }
}
