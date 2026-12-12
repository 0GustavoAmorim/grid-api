using Grid.Domain.Comum;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Dados;

/// <summary>Contexto EF Core principal da plataforma GRID configurado para PostgreSQL + PostGIS.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Piloto> Pilotos => Set<Piloto>();
    public DbSet<Rota> Rotas => Set<Rota>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("uuid-ossp");
        modelBuilder.HasPostgresExtension("postgis");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var agora = DateTimeOffset.UtcNow;

        foreach (var entrada in ChangeTracker.Entries<EntidadeBase>())
        {
            if (entrada.State == EntityState.Added)
            {
                entrada.Entity.CriadoEm = agora;
                entrada.Entity.AtualizadoEm = agora;
            }
            else if (entrada.State == EntityState.Modified)
            {
                entrada.Entity.AtualizadoEm = agora;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
