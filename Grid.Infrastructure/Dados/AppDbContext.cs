using Grid.Domain.Comum;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.Corrida.Entidades;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Dados;

/// <summary>Contexto EF Core principal da plataforma GRID configurado para PostgreSQL + PostGIS.</summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Piloto> Pilotos => Set<Piloto>();
    public DbSet<Carro> Carros => Set<Carro>();
    public DbSet<TokenAtualizacao> TokensAtualizacao => Set<TokenAtualizacao>();
    public DbSet<Rota> Rotas => Set<Rota>();
    public DbSet<TentativaRota> TentativasRota => Set<TentativaRota>();
    public DbSet<PontoTelemetria> PontosTelemetria => Set<PontoTelemetria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("postgis");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AplicarAuditoria();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        AplicarAuditoria();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Preenche CriadoEm/AtualizadoEm (UTC) das entidades adicionadas ou modificadas.</summary>
    private void AplicarAuditoria()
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
    }
}
