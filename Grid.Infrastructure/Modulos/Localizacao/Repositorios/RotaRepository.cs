using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Modulos.Localizacao.Repositorios;

/// <summary>Implementação EF Core do repositório de rotas cronometradas.</summary>
public sealed class RotaRepository(AppDbContext dbContext) : IRotaRepository
{
    public async Task<IReadOnlyList<Rota>> ListarPublicasAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Rotas
            .AsNoTracking()
            .Where(r => r.Publica)
            .OrderByDescending(r => r.Oficial)
            .ThenBy(r => r.Nome)
            .ToListAsync(cancellationToken);
    }

    public async Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.Rotas
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }
}
