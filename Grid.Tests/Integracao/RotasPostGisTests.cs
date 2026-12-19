using Grid.Infrastructure.Dados;
using Grid.Infrastructure.Dados.Seeds;
using Grid.Infrastructure.Modulos.Localizacao.Repositorios;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace Grid.Tests.Integracao;

public sealed class RotasPostGisTests : IAsyncLifetime
{
    private const int SridWgs84 = 4326;
    private static readonly Guid IdInterlagos = Guid.Parse("11111111-1111-4111-8111-111111111101");

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:16-3.4")
        .WithDatabase("grid_integracao_testes")
        .Build();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    [Fact]
    public async Task MigrateESeedIdempotente_DevePopularQuatroRotasPostGisEPermitirLeituraViaRepositorio()
    {
        var opcoes = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(
                _container.GetConnectionString(),
                npgsql => npgsql.UseNetTopologySuite())
            .Options;

        await using (var contextoMigracao = new AppDbContext(opcoes))
        {
            await contextoMigracao.Database.MigrateAsync();

            var seedService = new SeedRotasService(contextoMigracao);

            var inseridasPrimeiraExecucao = await seedService.ExecutarAsync();
            var inseridasSegundaExecucao = await seedService.ExecutarAsync();

            Assert.Equal(4, inseridasPrimeiraExecucao);
            Assert.Equal(0, inseridasSegundaExecucao);
            Assert.Equal(4, await contextoMigracao.Rotas.CountAsync());
        }

        await using var contextoLeitura = new AppDbContext(opcoes);
        var repositorio = new RotaRepository(contextoLeitura);

        var resultado = await repositorio.ListarVisiveisAsync(1, 20, null, null, CancellationToken.None);

        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(20, resultado.TamanhoPagina);
        Assert.Equal(4, resultado.TotalItens);
        Assert.Equal(4, resultado.Itens.Count);
        Assert.Equal(
            [
                "Autodromo Internacional de Curitiba - Trecho Oficial",
                "Franco da Rocha - ETEC a Ponte da Barragem de Mairipora",
                "Interlagos - S do Senna a Reta Oposta",
                "Velo Citta - Circuito Principal"
            ],
            resultado.Itens.Select(r => r.Nome).ToArray());

        foreach (var rota in resultado.Itens)
        {
            Assert.True(rota.DistanciaMetros > 0);
            Assert.NotNull(rota.PontoLargada);
            Assert.NotNull(rota.PontoChegada);
            Assert.Equal(SridWgs84, rota.PontoLargada.SRID);
            Assert.Equal(SridWgs84, rota.PontoChegada.SRID);
        }

        var pagina1 = await repositorio.ListarVisiveisAsync(1, 2, null, null, CancellationToken.None);
        Assert.Equal(4, pagina1.TotalItens);
        Assert.Equal(2, pagina1.Itens.Count);
        Assert.Equal(
            [
                "Autodromo Internacional de Curitiba - Trecho Oficial",
                "Franco da Rocha - ETEC a Ponte da Barragem de Mairipora"
            ],
            pagina1.Itens.Select(r => r.Nome).ToArray());

        var pagina2 = await repositorio.ListarVisiveisAsync(2, 2, null, null, CancellationToken.None);
        Assert.Equal(4, pagina2.TotalItens);
        Assert.Equal(2, pagina2.Itens.Count);
        Assert.Equal(
            [
                "Interlagos - S do Senna a Reta Oposta",
                "Velo Citta - Circuito Principal"
            ],
            pagina2.Itens.Select(r => r.Nome).ToArray());

        var interlagos = await repositorio.ObterPorIdAsync(IdInterlagos, CancellationToken.None);

        Assert.NotNull(interlagos);
        Assert.Equal("Interlagos - S do Senna a Reta Oposta", interlagos.Nome);
        Assert.Equal(1280.00m, interlagos.DistanciaMetros);
        Assert.Equal(SridWgs84, interlagos.PontoLargada.SRID);
        Assert.Equal(SridWgs84, interlagos.PontoChegada.SRID);
        Assert.Equal(SridWgs84, interlagos.Trajeto.SRID);
        Assert.True(interlagos.Trajeto.NumPoints >= 2);
        Assert.Equal(-46.69725, interlagos.PontoLargada.X, precision: 5);
        Assert.Equal(-23.70110, interlagos.PontoLargada.Y, precision: 5);
        Assert.Equal(-46.69295, interlagos.PontoChegada.X, precision: 5);
        Assert.Equal(-23.70615, interlagos.PontoChegada.Y, precision: 5);

        var inexistente = await repositorio.ObterPorIdAsync(Guid.NewGuid(), CancellationToken.None);
        Assert.Null(inexistente);
    }
}
