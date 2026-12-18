using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Entidades;
using Grid.Domain.Modulos.Corrida.Enums;
using Grid.Infrastructure.Dados;
using Grid.Infrastructure.Dados.Seeds;
using Grid.Infrastructure.Modulos.AuthGaragem.Repositorios;
using Grid.Infrastructure.Modulos.Corrida.Repositorios;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace Grid.Tests.Integracao;

public sealed class GaragemERankingClassePostGisTests : IAsyncLifetime
{
    private static readonly Guid IdInterlagos = Guid.Parse("11111111-1111-4111-8111-111111111101");

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:16-3.4")
        .WithDatabase("grid_integracao_garagem_testes")
        .Build();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    [Fact]
    public async Task CarroERankingPorClasse_DevemPersistirCarrosEFiltrarRankingELiderPorClasse()
    {
        var opcoes = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(
                _container.GetConnectionString(),
                npgsql => npgsql.UseNetTopologySuite())
            .Options;

        var pilotoAId = Guid.CreateVersion7();
        var pilotoBId = Guid.CreateVersion7();
        var carroSId = Guid.CreateVersion7();
        var carroBId = Guid.CreateVersion7();

        await using (var contextoSetup = new AppDbContext(opcoes))
        {
            await contextoSetup.Database.MigrateAsync();
            await new SeedRotasService(contextoSetup).ExecutarAsync();

            var agora = DateTimeOffset.UtcNow;
            var usuarioA = new Usuario
            {
                Id = Guid.CreateVersion7(),
                Email = "a@grid.dev",
                EmailNormalizado = "A@GRID.DEV",
                SenhaHash = "hash",
                Ativo = true,
                CriadoEm = agora,
                AtualizadoEm = agora
            };
            var usuarioB = new Usuario
            {
                Id = Guid.CreateVersion7(),
                Email = "b@grid.dev",
                EmailNormalizado = "B@GRID.DEV",
                SenhaHash = "hash",
                Ativo = true,
                CriadoEm = agora,
                AtualizadoEm = agora
            };

            contextoSetup.Usuarios.AddRange(usuarioA, usuarioB);
            contextoSetup.Pilotos.AddRange(
                new Piloto
                {
                    Id = pilotoAId,
                    UsuarioId = usuarioA.Id,
                    Apelido = "PilotoA",
                    ApelidoNormalizado = "PILOTOA",
                    AceitouTermoSeguranca = true,
                    VersaoTermoSeguranca = "1.0",
                    TermoSegurancaAceitoEm = agora,
                    CriadoEm = agora,
                    AtualizadoEm = agora
                },
                new Piloto
                {
                    Id = pilotoBId,
                    UsuarioId = usuarioB.Id,
                    Apelido = "PilotoB",
                    ApelidoNormalizado = "PILOTOB",
                    AceitouTermoSeguranca = true,
                    VersaoTermoSeguranca = "1.0",
                    TermoSegurancaAceitoEm = agora,
                    CriadoEm = agora,
                    AtualizadoEm = agora
                });

            await contextoSetup.SaveChangesAsync();

            var carroRepo = new CarroRepository(contextoSetup);
            await carroRepo.AdicionarAsync(new Carro
            {
                Id = carroSId,
                PilotoId = pilotoAId,
                Marca = "Porsche",
                Modelo = "911 GT3",
                Ano = 2023,
                Tracao = TipoTracao.RWD,
                PotenciaCv = 510,
                PesoKg = 1435m,
                Preparacao = EstagioPreparacao.Pista,
                RelacaoPesoPotenciaKgPorCv = 2.814m,
                RelacaoPotenciaPesoCvPorTon = 355.40m,
                Classe = ClasseCarro.S,
                Principal = true,
                Ativo = true,
                CriadoEm = agora,
                AtualizadoEm = agora
            }, CancellationToken.None);

            await carroRepo.AdicionarAsync(new Carro
            {
                Id = carroBId,
                PilotoId = pilotoBId,
                Marca = "Honda",
                Modelo = "Civic Si",
                Ano = 2008,
                Tracao = TipoTracao.FWD,
                PotenciaCv = 200,
                PesoKg = 1300m,
                Preparacao = EstagioPreparacao.Original,
                RelacaoPesoPotenciaKgPorCv = 6.500m,
                RelacaoPotenciaPesoCvPorTon = 153.85m,
                Classe = ClasseCarro.B,
                Principal = true,
                Ativo = true,
                CriadoEm = agora,
                AtualizadoEm = agora
            }, CancellationToken.None);

            contextoSetup.TentativasRota.AddRange(
                new TentativaRota
                {
                    Id = Guid.CreateVersion7(),
                    RotaId = IdInterlagos,
                    PilotoId = pilotoAId,
                    CarroId = carroSId,
                    ClasseCarro = ClasseCarro.S,
                    Status = StatusTentativa.Verificada,
                    IniciadaEm = agora,
                    FinalizadaEm = agora.AddSeconds(35),
                    TempoTotal = TimeSpan.FromSeconds(35),
                    VelocidadeMediaKmh = 131.0,
                    VelocidadeMaximaKmh = 210.0,
                    DistanciaPercorridaMetros = 1280.0,
                    CriadoEm = agora,
                    AtualizadoEm = agora
                },
                new TentativaRota
                {
                    Id = Guid.CreateVersion7(),
                    RotaId = IdInterlagos,
                    PilotoId = pilotoBId,
                    CarroId = carroBId,
                    ClasseCarro = ClasseCarro.B,
                    Status = StatusTentativa.Verificada,
                    IniciadaEm = agora,
                    FinalizadaEm = agora.AddSeconds(44),
                    TempoTotal = TimeSpan.FromSeconds(44),
                    VelocidadeMediaKmh = 104.0,
                    VelocidadeMaximaKmh = 165.0,
                    DistanciaPercorridaMetros = 1280.0,
                    CriadoEm = agora,
                    AtualizadoEm = agora
                });

            await contextoSetup.SaveChangesAsync();
        }

        await using var contextoLeitura = new AppDbContext(opcoes);
        var rankingRepo = new RankingRotaRepository(contextoLeitura);

        var rankingGeral = await rankingRepo.ObterRankingAsync(IdInterlagos, 1, 10, classe: null, CancellationToken.None);
        Assert.Equal(2, rankingGeral.TotalItens);
        Assert.Equal("Porsche 911 GT3", rankingGeral.Itens[0].ModeloCarro);
        Assert.Equal(ClasseCarro.S, rankingGeral.Itens[0].ClasseCarro);

        var rankingClasseB = await rankingRepo.ObterRankingAsync(IdInterlagos, 1, 10, ClasseCarro.B, CancellationToken.None);
        Assert.Equal(1, rankingClasseB.TotalItens);
        var liderB = Assert.Single(rankingClasseB.Itens);
        Assert.Equal(1, liderB.Posicao);
        Assert.Equal("Honda Civic Si", liderB.ModeloCarro);
        Assert.Equal(ClasseCarro.B, liderB.ClasseCarro);

        var liderClasseS = await rankingRepo.ObterLiderAsync(IdInterlagos, ClasseCarro.S, CancellationToken.None);
        Assert.NotNull(liderClasseS);
        Assert.Equal("Porsche 911 GT3", liderClasseS.ModeloCarro);

        var liderClasseD = await rankingRepo.ObterLiderAsync(IdInterlagos, ClasseCarro.D, CancellationToken.None);
        Assert.Null(liderClasseD);
    }
}
