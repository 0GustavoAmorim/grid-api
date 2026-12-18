using Grid.Domain.Modulos.Corrida.Entidades;
using Grid.Domain.Modulos.Corrida.Enums;
using Grid.Infrastructure.Dados;
using Grid.Infrastructure.Dados.Seeds;
using Grid.Infrastructure.Modulos.Corrida.Repositorios;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace Grid.Tests.Integracao;

public sealed class RankingRotaPostGisTests : IAsyncLifetime
{
    private static readonly Guid IdInterlagos = Guid.Parse("11111111-1111-4111-8111-111111111101");
    private static readonly Guid IdCuritiba = Guid.Parse("11111111-1111-4111-8111-111111111102");

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:16-3.4")
        .WithDatabase("grid_integracao_ranking_testes")
        .Build();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    [Fact]
    public async Task RankingRotaRepository_DeveFiltrarVerificadasSelecionarMelhorPorPilotoEPaginar()
    {
        var opcoes = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(
                _container.GetConnectionString(),
                npgsql => npgsql.UseNetTopologySuite())
            .Options;

        await using (var contextoSetup = new AppDbContext(opcoes))
        {
            await contextoSetup.Database.MigrateAsync();
            var seedService = new SeedRotasService(contextoSetup);
            await seedService.ExecutarAsync();

            var pilotoA = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1");
            var pilotoB = Guid.Parse("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbb2");
            var pilotoC = Guid.Parse("cccccccc-cccc-4ccc-8ccc-ccccccccccc3");
            var agora = DateTimeOffset.UtcNow;

            contextoSetup.TentativasRota.AddRange(
                // Piloto A: melhor 42s, outra verificada 50s, e uma rejeitada 10s (deve ser ignorada)
                CriarTentativa(IdInterlagos, pilotoA, StatusTentativa.Verificada, TimeSpan.FromSeconds(50), agora.AddMinutes(-10)),
                CriarTentativa(IdInterlagos, pilotoA, StatusTentativa.Verificada, TimeSpan.FromSeconds(42), agora.AddMinutes(-5)),
                CriarTentativa(IdInterlagos, pilotoA, StatusTentativa.Rejeitada, TimeSpan.FromSeconds(10), agora.AddMinutes(-1)),
                // Piloto B: 38s (deve ser o lider!)
                CriarTentativa(IdInterlagos, pilotoB, StatusTentativa.Verificada, TimeSpan.FromSeconds(38), agora.AddMinutes(-8)),
                // Piloto C: 45s (3o lugar)
                CriarTentativa(IdInterlagos, pilotoC, StatusTentativa.Verificada, TimeSpan.FromSeconds(45), agora.AddMinutes(-3)));

            await contextoSetup.SaveChangesAsync();
        }

        await using var contextoLeitura = new AppDbContext(opcoes);
        var repositorio = new RankingRotaRepository(contextoLeitura);

        var pagina1 = await repositorio.ObterRankingAsync(IdInterlagos, pagina: 1, tamanhoPagina: 2, classe: null, CancellationToken.None);
        Assert.Equal(3, pagina1.TotalItens);
        Assert.Equal(2, pagina1.Itens.Count);
        Assert.Equal(1, pagina1.Itens[0].Posicao);
        Assert.Equal(TimeSpan.FromSeconds(38), pagina1.Itens[0].TempoTotal);
        Assert.Equal(2, pagina1.Itens[1].Posicao);
        Assert.Equal(TimeSpan.FromSeconds(42), pagina1.Itens[1].TempoTotal);

        var pagina2 = await repositorio.ObterRankingAsync(IdInterlagos, pagina: 2, tamanhoPagina: 2, classe: null, CancellationToken.None);
        Assert.Equal(3, pagina2.TotalItens);
        var terceiro = Assert.Single(pagina2.Itens);
        Assert.Equal(3, terceiro.Posicao);
        Assert.Equal(TimeSpan.FromSeconds(45), terceiro.TempoTotal);

        var lider = await repositorio.ObterLiderAsync(IdInterlagos, classe: null, CancellationToken.None);
        Assert.NotNull(lider);
        Assert.Equal(1, lider.Posicao);
        Assert.Equal(TimeSpan.FromSeconds(38), lider.TempoTotal);

        var rankingVazio = await repositorio.ObterRankingAsync(IdCuritiba, pagina: 1, tamanhoPagina: 20, classe: null, CancellationToken.None);
        Assert.Equal(0, rankingVazio.TotalItens);
        Assert.Empty(rankingVazio.Itens);

        var liderVazio = await repositorio.ObterLiderAsync(IdCuritiba, classe: null, CancellationToken.None);
        Assert.Null(liderVazio);
    }

    private static TentativaRota CriarTentativa(
        Guid rotaId,
        Guid pilotoId,
        StatusTentativa status,
        TimeSpan tempoTotal,
        DateTimeOffset criadaEm)
    {
        return new TentativaRota
        {
            Id = Guid.CreateVersion7(),
            RotaId = rotaId,
            PilotoId = pilotoId,
            Status = status,
            MotivoRejeicao = status == StatusTentativa.Rejeitada ? "Salto de GPS" : null,
            IniciadaEm = criadaEm,
            FinalizadaEm = criadaEm.Add(tempoTotal),
            TempoTotal = tempoTotal,
            VelocidadeMediaKmh = 110.0,
            VelocidadeMaximaKmh = 175.0,
            ZeroACemSegundos = 5.0,
            DistanciaPercorridaMetros = 1280.0,
            CriadoEm = criadaEm,
            AtualizadoEm = criadaEm
        };
    }
}
