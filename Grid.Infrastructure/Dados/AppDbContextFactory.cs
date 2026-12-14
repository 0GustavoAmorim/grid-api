using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Grid.Infrastructure.Dados;

/// <summary>Fábrica de tempo de design para geração de migrations EF Core sem depender de credenciais versionadas.</summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string ConnectionStringDesignTimePadrao = "Host=localhost;Database=grid_design_time";

    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("GRID_DESIGN_TIME_CONNECTION_STRING")
            ?? ConnectionStringDesignTimePadrao;

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.UseNetTopologySuite());

        return new AppDbContext(optionsBuilder.Options);
    }
}
