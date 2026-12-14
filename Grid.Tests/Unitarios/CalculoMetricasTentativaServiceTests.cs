using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.Corrida.DTOs.Requests;
using Grid.Application.Modulos.Corrida.Servicos;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class CalculoMetricasTentativaServiceTests
{
    private readonly CalculoMetricasTentativaService _servico = new();

    [Fact]
    public void Calcular_DeveCalcularTempoDistanciaVelocidadesEZeroACem_QuandoAtingirCemKmh()
    {
        var t0 = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 0.0, 200.0, 775.0, 4.0, t0),
            new PontoTelemetriaRequest(2, -46.69860, -23.70245, 50.0, 215.0, 772.0, 4.0, t0.AddSeconds(4)),
            new PontoTelemetriaRequest(3, -46.69980, -23.70360, 100.0, 215.0, 770.0, 4.0, t0.AddSeconds(8)),
            new PontoTelemetriaRequest(4, -46.69295, -23.70615, 160.0, 140.0, 768.0, 4.0, t0.AddSeconds(30))
        };

        var metricas = _servico.Calcular(pontos);

        Assert.Equal(t0, metricas.IniciadaEm);
        Assert.Equal(t0.AddSeconds(30), metricas.FinalizadaEm);
        Assert.Equal(TimeSpan.FromSeconds(30), metricas.TempoTotal);
        Assert.Equal(160.0, metricas.VelocidadeMaximaKmh);
        Assert.True(metricas.DistanciaPercorridaMetros > 1000.0);
        Assert.True(metricas.VelocidadeMediaKmh > 100.0);
        Assert.Equal(8.0, metricas.ZeroACemSegundos);
    }

    [Fact]
    public void Calcular_DeveRetornarZeroACemNulo_QuandoNaoAtingirCemKmh()
    {
        var t0 = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 10.0, 200.0, null, null, t0),
            new PontoTelemetriaRequest(2, -46.69860, -23.70245, 85.0, 215.0, null, null, t0.AddSeconds(10))
        };

        var metricas = _servico.Calcular(pontos);

        Assert.Null(metricas.ZeroACemSegundos);
        Assert.Equal(85.0, metricas.VelocidadeMaximaKmh);
    }

    [Fact]
    public void Calcular_DeveRetornarZeroACemNulo_QuandoLargadaForLancadaAcimaDeCincoKmh()
    {
        var t0 = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 80.0, 200.0, null, null, t0),
            new PontoTelemetriaRequest(2, -46.69860, -23.70245, 110.0, 215.0, null, null, t0.AddSeconds(2))
        };

        var metricas = _servico.Calcular(pontos);

        Assert.Null(metricas.ZeroACemSegundos);
        Assert.Equal(110.0, metricas.VelocidadeMaximaKmh);
    }

    [Fact]
    public void Calcular_DeveLancarRegraNegocioException_QuandoTempoTotalForZero()
    {
        var t0 = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var pontos = new[]
        {
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 0.0, 200.0, null, null, t0),
            new PontoTelemetriaRequest(2, -46.69860, -23.70245, 50.0, 215.0, null, null, t0)
        };

        var excecao = Assert.Throws<RegraNegocioException>(() => _servico.Calcular(pontos));
        Assert.Equal("CORRIDA.TEMPO_INVALIDO", excecao.Codigo);
    }
}
