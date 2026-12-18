using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Modulos.AuthGaragem.Repositorios;

/// <summary>Implementação EF Core do repositório de carros da garagem virtual.</summary>
public sealed class CarroRepository : ICarroRepository
{
    private readonly AppDbContext _dbContext;

    public CarroRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Carro>> ListarAtivosPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken)
    {
        return await _dbContext.Carros
            .AsNoTracking()
            .Where(c => c.PilotoId == pilotoId && c.Ativo)
            .OrderByDescending(c => c.Principal)
            .ThenBy(c => c.CriadoEm)
            .ToListAsync(cancellationToken);
    }

    public async Task<Carro?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Carros
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Carro?> ObterPrincipalPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken)
    {
        return await _dbContext.Carros
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.PilotoId == pilotoId && c.Ativo && c.Principal, cancellationToken);
    }

    public async Task AdicionarAsync(Carro carro, CancellationToken cancellationToken)
    {
        _dbContext.Carros.Add(carro);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AtualizarAsync(Carro carro, CancellationToken cancellationToken)
    {
        if (_dbContext.Entry(carro).State == EntityState.Detached)
        {
            _dbContext.Carros.Update(carro);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DesmarcarPrincipaisPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken)
    {
        var agora = DateTimeOffset.UtcNow;

        await _dbContext.Carros
            .Where(c => c.PilotoId == pilotoId && c.Ativo && c.Principal)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(c => c.Principal, false)
                    .SetProperty(c => c.AtualizadoEm, agora),
                cancellationToken);
    }
}
