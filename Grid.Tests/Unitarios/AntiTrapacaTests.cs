using Grid.Application.Modulos.Corrida.DTOs.Requests;
using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Modelos;
using Grid.Application.Modulos.Corrida.Servicos.AntiTrapaca;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class AntiTrapacaTests
{
    private static readonly DateTimeOffset TempoBase = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task RegraAderenciaTrajeto_DeveAprovar_QuandoNaoHouverPontosForaDaTolerancia()
    {
        var regra = new RegraAderenciaTrajeto(
            new VerificadorAderenciaFalso(new ResultadoAderenciaTrajeto(0, 12.4)));
        var contexto = CriarContextoPadrao();

        var resultado = await regra.ValidarAsync(contexto, CancellationToken.None);

        Assert.True(resultado.Aprovada);
        Assert.Null(resultado.Motivo);
    }

    [Fact]
    public async Task RegraAderenciaTrajeto_DeveReprovar_QuandoHouverPontosForaDaTolerancia()
    {
        var regra = new RegraAderenciaTrajeto(
            new VerificadorAderenciaFalso(new ResultadoAderenciaTrajeto(3, 145.7)));
        var contexto = CriarContextoPadrao();

        var resultado = await regra.ValidarAsync(contexto, CancellationToken.None);

        Assert.False(resultado.Aprovada);
        Assert.Contains("3 ponto(s) fora da tolerância", resultado.Motivo);
        Assert.Contains($"{145.7:F1} m", resultado.Motivo);
    }

    [Fact]
    public async Task RegraSaltoGps_DeveAprovar_QuandoVelocidadeImplicitaForDentroDoLimite()
    {
        var regra = new RegraSaltoGps();
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 60.0, 180.0, null, null, TempoBase),
            new PontoTelemetriaRequest(2, -46.69755, -23.70140, 80.0, 180.0, null, null, TempoBase.AddSeconds(2))
        };

        var resultado = await regra.ValidarAsync(new ContextoAntiTrapaca(Guid.NewGuid(), pontos), CancellationToken.None);

        Assert.True(resultado.Aprovada);
        Assert.Null(resultado.Motivo);
    }

    [Fact]
    public async Task RegraSaltoGps_DeveReprovar_QuandoVelocidadeImplicitaExceder400Kmh()
    {
        var regra = new RegraSaltoGps();
        // ~1.1 km em 2 segundos (~2000 km/h)
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 60.0, 180.0, null, null, TempoBase),
            new PontoTelemetriaRequest(2, -46.69725, -23.71110, 60.0, 180.0, null, null, TempoBase.AddSeconds(2))
        };

        var resultado = await regra.ValidarAsync(new ContextoAntiTrapaca(Guid.NewGuid(), pontos), CancellationToken.None);

        Assert.False(resultado.Aprovada);
        Assert.Contains("Salto de GPS", resultado.Motivo);
    }

    [Fact]
    public async Task RegraSaltoGps_DeveReprovar_QuandoDeslocamentoForMaiorQue10mSemIntervaloDeTempo()
    {
        var regra = new RegraSaltoGps();
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 60.0, 180.0, null, null, TempoBase),
            new PontoTelemetriaRequest(2, -46.69725, -23.70210, 60.0, 180.0, null, null, TempoBase)
        };

        var resultado = await regra.ValidarAsync(new ContextoAntiTrapaca(Guid.NewGuid(), pontos), CancellationToken.None);

        Assert.False(resultado.Aprovada);
        Assert.Contains("sem intervalo de tempo", resultado.Motivo);
    }

    [Fact]
    public async Task RegraDensidadePontos_DeveAprovar_QuandoDensidadeELacunasForemValidas()
    {
        var regra = new RegraDensidadePontos();
        // 4 pontos em 6 segundos -> densidade 0.67 >= 0.5 e lacuna 2s <= 5s
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 0.0, 180.0, null, null, TempoBase),
            new PontoTelemetriaRequest(2, -46.69750, -23.70140, 40.0, 180.0, null, null, TempoBase.AddSeconds(2)),
            new PontoTelemetriaRequest(3, -46.69780, -23.70170, 70.0, 180.0, null, null, TempoBase.AddSeconds(4)),
            new PontoTelemetriaRequest(4, -46.69810, -23.70200, 90.0, 180.0, null, null, TempoBase.AddSeconds(6))
        };

        var resultado = await regra.ValidarAsync(new ContextoAntiTrapaca(Guid.NewGuid(), pontos), CancellationToken.None);

        Assert.True(resultado.Aprovada);
        Assert.Null(resultado.Motivo);
    }

    [Fact]
    public async Task RegraDensidadePontos_DeveReprovar_QuandoHouverLacunaMaiorQue5Segundos()
    {
        var regra = new RegraDensidadePontos();
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 0.0, 180.0, null, null, TempoBase),
            new PontoTelemetriaRequest(2, -46.69750, -23.70140, 40.0, 180.0, null, null, TempoBase.AddSeconds(6))
        };

        var resultado = await regra.ValidarAsync(new ContextoAntiTrapaca(Guid.NewGuid(), pontos), CancellationToken.None);

        Assert.False(resultado.Aprovada);
        Assert.Contains("Lacuna excessiva", resultado.Motivo);
    }

    [Fact]
    public async Task RegraDensidadePontos_DeveReprovar_QuandoDensidadeMediaForMenorQueMeioPontoPorSegundo()
    {
        var regra = new RegraDensidadePontos();
        // 3 pontos em 8 segundos -> 0.375 ponto/s (< 0.5), mesmo com lacuna <= 5s (4s cada)
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 0.0, 180.0, null, null, TempoBase),
            new PontoTelemetriaRequest(2, -46.69750, -23.70140, 40.0, 180.0, null, null, TempoBase.AddSeconds(4)),
            new PontoTelemetriaRequest(3, -46.69780, -23.70170, 70.0, 180.0, null, null, TempoBase.AddSeconds(8))
        };

        var resultado = await regra.ValidarAsync(new ContextoAntiTrapaca(Guid.NewGuid(), pontos), CancellationToken.None);

        Assert.False(resultado.Aprovada);
        Assert.Contains("Densidade insuficiente", resultado.Motivo);
    }

    [Fact]
    public async Task ValidadorAntiTrapacaService_DeveConsolidarMotivosEUsarFallbackQuandoMotivoForVazio()
    {
        var regras = new IRegraAntiTrapaca[]
        {
            new RegraFalsa("RegraOk", new ResultadoRegraAntiTrapaca(true, null)),
            new RegraFalsa("RegraComMotivo", new ResultadoRegraAntiTrapaca(false, "Motivo explícito")),
            new RegraFalsa("RegraSemMotivo", new ResultadoRegraAntiTrapaca(false, "   "))
        };

        var validador = new ValidadorAntiTrapacaService(regras);
        var resultado = await validador.ValidarAsync(CriarContextoPadrao(), CancellationToken.None);

        Assert.False(resultado.Aprovada);
        Assert.Equal(2, resultado.Motivos.Count);
        Assert.Equal("Motivo explícito", resultado.Motivos[0]);
        Assert.Equal("Regra 'RegraSemMotivo' reprovada.", resultado.Motivos[1]);
    }

    [Fact]
    public async Task ValidadorAntiTrapacaService_DeveAprovar_QuandoTodasAsRegrasAprovarem()
    {
        var regras = new IRegraAntiTrapaca[]
        {
            new RegraFalsa("Regra1", new ResultadoRegraAntiTrapaca(true, null)),
            new RegraFalsa("Regra2", new ResultadoRegraAntiTrapaca(true, null))
        };

        var validador = new ValidadorAntiTrapacaService(regras);
        var resultado = await validador.ValidarAsync(CriarContextoPadrao(), CancellationToken.None);

        Assert.True(resultado.Aprovada);
        Assert.Empty(resultado.Motivos);
    }

    private static ContextoAntiTrapaca CriarContextoPadrao()
    {
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 0.0, 180.0, null, null, TempoBase),
            new PontoTelemetriaRequest(2, -46.69860, -23.70245, 90.0, 210.0, null, null, TempoBase.AddSeconds(2))
        };

        return new ContextoAntiTrapaca(Guid.NewGuid(), pontos);
    }

    private sealed class VerificadorAderenciaFalso : IVerificadorAderenciaTrajetoRepository
    {
        private readonly ResultadoAderenciaTrajeto _resultado;

        public VerificadorAderenciaFalso(ResultadoAderenciaTrajeto resultado) => _resultado = resultado;

        public Task<ResultadoAderenciaTrajeto> VerificarAderenciaAsync(
            Guid rotaId,
            IReadOnlyList<PontoVerificacaoCerca> pontos,
            CancellationToken cancellationToken)
            => Task.FromResult(_resultado);
    }

    private sealed class RegraFalsa : IRegraAntiTrapaca
    {
        private readonly ResultadoRegraAntiTrapaca _resultado;

        public RegraFalsa(string nome, ResultadoRegraAntiTrapaca resultado)
        {
            Nome = nome;
            _resultado = resultado;
        }

        public string Nome { get; }

        public Task<ResultadoRegraAntiTrapaca> ValidarAsync(
            ContextoAntiTrapaca contexto,
            CancellationToken cancellationToken)
            => Task.FromResult(_resultado);
    }
}
