using Grid.Domain.Modulos.Corrida.Entidades;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Modulos.Corrida.Repositorios;

/// <summary>Implementação EF Core do repositório de tentativas de rota cronometradas.</summary>
public sealed class TentativaRepository : ITentativaRepository
{
    private readonly AppDbContext _dbContext;

    public TentativaRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AdicionarAsync(TentativaRota tentativa, CancellationToken cancellationToken)
    {
        _dbContext.TentativasRota.Add(tentativa);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TentativaRota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.TentativasRota
            .AsNoTracking()
            .Include(t => t.Pontos.OrderBy(p => p.Sequencia))
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }
}
