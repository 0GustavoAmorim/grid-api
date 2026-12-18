using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Modulos.AuthGaragem.Repositorios;

/// <summary>Implementação EF Core do repositório de pilotos.</summary>
public sealed class PilotoRepository : IPilotoRepository
{
    private readonly AppDbContext _dbContext;

    public PilotoRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Piloto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Pilotos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<Piloto?> ObterPorUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken)
    {
        return await _dbContext.Pilotos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId, cancellationToken);
    }

    public async Task<bool> ExisteApelidoAsync(string apelidoNormalizado, CancellationToken cancellationToken)
    {
        return await _dbContext.Pilotos
            .AsNoTracking()
            .AnyAsync(p => p.ApelidoNormalizado == apelidoNormalizado, cancellationToken);
    }

    public async Task AdicionarAsync(Piloto piloto, CancellationToken cancellationToken)
    {
        _dbContext.Pilotos.Add(piloto);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AtualizarAsync(Piloto piloto, CancellationToken cancellationToken)
    {
        _dbContext.Pilotos.Update(piloto);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
