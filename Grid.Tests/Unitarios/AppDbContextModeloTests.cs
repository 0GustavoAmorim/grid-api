using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class AppDbContextModeloTests
{
    private const string ConnectionStringTeste =
        "Host=localhost;Database=grid_modelo_teste";

    [Fact]
    public void AppDbContext_DeveConfigurarTabelasEmPortuguesEColunasPostGisComIndicesGist()
    {
        var opcoes = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionStringTeste, npgsql => npgsql.UseNetTopologySuite())
            .Options;

        using var contexto = new AppDbContext(opcoes);

        var usuario = contexto.Model.FindEntityType(typeof(Usuario));
        var piloto = contexto.Model.FindEntityType(typeof(Piloto));
        var rota = contexto.Model.FindEntityType(typeof(Rota));

        Assert.NotNull(usuario);
        Assert.NotNull(piloto);
        Assert.NotNull(rota);

        Assert.Equal("usuarios", usuario.GetTableName());
        Assert.Equal("pilotos", piloto.GetTableName());
        Assert.Equal("rotas", rota.GetTableName());

        Assert.False(usuario.FindProperty(nameof(Usuario.Ativo))!.TryGetDefaultValue(out _));
        Assert.False(piloto.FindProperty(nameof(Piloto.PontuacaoElo))!.TryGetDefaultValue(out _));

        Assert.Equal("geography (point, 4326)", rota.FindProperty(nameof(Rota.PontoLargada))!.GetColumnType());
        Assert.Equal("geography (point, 4326)", rota.FindProperty(nameof(Rota.PontoChegada))!.GetColumnType());
        Assert.Equal("geography (linestring, 4326)", rota.FindProperty(nameof(Rota.Trajeto))!.GetColumnType());

        var indicesGist = rota.GetIndexes()
            .Where(i => string.Equals(i.GetMethod(), "gist", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Equal(3, indicesGist.Count);

        var indicePublicaOficial = rota.GetIndexes()
            .FirstOrDefault(i => i.Properties.Select(p => p.Name).SequenceEqual([nameof(Rota.Publica), nameof(Rota.Oficial)]));

        Assert.Null(indicePublicaOficial);
    }
}
