using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Modulos.AuthGaragem.Repositorios;

/// <summary>Implementação EF Core do repositório de usuários.</summary>
public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _dbContext;

    public UsuarioRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Usuario?> ObterPorEmailNormalizadoAsync(string emailNormalizado, CancellationToken cancellationToken)
    {
        return await _dbContext.Usuarios
            .AsNoTracking()
            .Include(u => u.Piloto)
            .FirstOrDefaultAsync(u => u.EmailNormalizado == emailNormalizado, cancellationToken);
    }

    public async Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Usuarios
            .AsNoTracking()
            .Include(u => u.Piloto)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<bool> ExisteEmailAsync(string emailNormalizado, CancellationToken cancellationToken)
    {
        return await _dbContext.Usuarios
            .AsNoTracking()
            .AnyAsync(u => u.EmailNormalizado == emailNormalizado, cancellationToken);
    }

    public async Task AdicionarAsync(Usuario usuario, CancellationToken cancellationToken)
    {
        _dbContext.Usuarios.Add(usuario);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AtualizarAsync(Usuario usuario, CancellationToken cancellationToken)
    {
        if (_dbContext.Entry(usuario).State == EntityState.Detached)
        {
            _dbContext.Usuarios.Update(usuario);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
