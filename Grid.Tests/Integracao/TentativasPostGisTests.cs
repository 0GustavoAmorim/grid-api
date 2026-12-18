using Grid.Domain.Modulos.Corrida.Entidades;
using Grid.Domain.Modulos.Corrida.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Infrastructure.Dados;
using Grid.Infrastructure.Dados.Seeds;
using Grid.Infrastructure.Modulos.Corrida.Repositorios;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Testcontainers.PostgreSql;
using Xunit;

namespace Grid.Tests.Integracao;

public sealed class TentativasPostGisTests : IAsyncLifetime
{
    private const int SridWgs84 = 4326;
    private static readonly Guid IdInterlagos = Guid.Parse("11111111-1111-4111-8111-111111111101");

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:16-3.4")
        .WithDatabase("grid_integracao_tentativas_testes")
        .Build();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    [Fact]
    public async Task VerificadorCercaETentativaRepository_DevemValidarPassagemPostGisEPersistirTentativaComPontos()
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
        }

        await using var contexto = new AppDbContext(opcoes);
        var verificador = new VerificadorCercaRotaRepository(contexto);

        var pontos = new List<PontoVerificacaoCerca>
        {
            new PontoVerificacaoCerca(0, -46.71000, -23.69000),
            new PontoVerificacaoCerca(1, -46.69725, -23.70110),
            new PontoVerificacaoCerca(2, -46.69500, -23.70350),
            new PontoVerificacaoCerca(3, -46.69295, -23.70615),
            new PontoVerificacaoCerca(4, -46.69000, -23.71000)
        };

        var resultado = await verificador.VerificarPassagemLargadaChegadaAsync(
            IdInterlagos,
            pontos,
            CancellationToken.None);

        Assert.Equal(1, resultado.IndiceLargada);
        Assert.Equal(3, resultado.IndiceChegada);

        var pontosSemLargada = new List<PontoVerificacaoCerca>
        {
            new PontoVerificacaoCerca(0, -46.69295, -23.70615)
        };

        var resultadoSemLargada = await verificador.VerificarPassagemLargadaChegadaAsync(
            IdInterlagos,
            pontosSemLargada,
            CancellationToken.None);

        Assert.Null(resultadoSemLargada.IndiceLargada);
        Assert.Null(resultadoSemLargada.IndiceChegada);

        var tentativaId = Guid.CreateVersion7();
        var agora = DateTimeOffset.UtcNow;
        var tentativa = new TentativaRota
        {
            Id = tentativaId,
            RotaId = IdInterlagos,
            PilotoId = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"),
            Status = StatusTentativa.Verificada,
            IniciadaEm = agora,
            FinalizadaEm = agora.AddSeconds(42),
            TempoTotal = TimeSpan.FromSeconds(42),
            VelocidadeMediaKmh = 109.7,
            VelocidadeMaximaKmh = 165.4,
            ZeroACemSegundos = 5.2,
            DistanciaPercorridaMetros = 1280.0,
            Pontos = new List<PontoTelemetria>
            {
                new PontoTelemetria
                {
                    Id = Guid.CreateVersion7(),
                    TentativaRotaId = tentativaId,
                    Sequencia = 2,
                    Posicao = new Point(-46.69295, -23.70615) { SRID = SridWgs84 },
                    VelocidadeKmh = 165.4,
                    DirecaoGraus = 180,
                    RegistradoEm = agora.AddSeconds(42)
                },
                new PontoTelemetria
                {
                    Id = Guid.CreateVersion7(),
                    TentativaRotaId = tentativaId,
                    Sequencia = 1,
                    Posicao = new Point(-46.69725, -23.70110) { SRID = SridWgs84 },
                    VelocidadeKmh = 0,
                    DirecaoGraus = 180,
                    RegistradoEm = agora
                }
            }
        };

        var tentativaRepository = new TentativaRepository(contexto);
        await tentativaRepository.AdicionarAsync(tentativa, CancellationToken.None);

        await using var contextoLeitura = new AppDbContext(opcoes);
        var leituraRepository = new TentativaRepository(contextoLeitura);
        var tentativaLida = await leituraRepository.ObterPorIdAsync(tentativaId, CancellationToken.None);

        Assert.NotNull(tentativaLida);
        Assert.Equal(StatusTentativa.Verificada, tentativaLida.Status);
        Assert.Equal(TimeSpan.FromSeconds(42), tentativaLida.TempoTotal);
        Assert.Equal(2, tentativaLida.Pontos.Count);
        Assert.Equal(1, tentativaLida.Pontos[0].Sequencia);
        Assert.Equal(2, tentativaLida.Pontos[1].Sequencia);
        Assert.Equal(SridWgs84, tentativaLida.Pontos[0].Posicao.SRID);

        var verificadorAderencia = new VerificadorAderenciaTrajetoRepository(contextoLeitura);
        var pontosAderentes = new List<PontoVerificacaoCerca>
        {
            new PontoVerificacaoCerca(0, -46.69725, -23.70110),
            new PontoVerificacaoCerca(1, -46.69860, -23.70245),
            new PontoVerificacaoCerca(2, -46.69295, -23.70615)
        };

        var aderenciaOk = await verificadorAderencia.VerificarAderenciaAsync(
            IdInterlagos,
            pontosAderentes,
            CancellationToken.None);

        Assert.Equal(0, aderenciaOk.QuantidadePontosFora);
        Assert.True(aderenciaOk.MaiorDesvioMetros <= 1.0);

        var pontosComDesvio = new List<PontoVerificacaoCerca>
        {
            new PontoVerificacaoCerca(0, -46.69725, -23.70110),
            new PontoVerificacaoCerca(1, -46.70500, -23.70500),
            new PontoVerificacaoCerca(2, -46.69295, -23.70615)
        };

        var aderenciaReprovada = await verificadorAderencia.VerificarAderenciaAsync(
            IdInterlagos,
            pontosComDesvio,
            CancellationToken.None);

        Assert.Equal(1, aderenciaReprovada.QuantidadePontosFora);
        Assert.True(aderenciaReprovada.MaiorDesvioMetros > 35.0);
    }
}
