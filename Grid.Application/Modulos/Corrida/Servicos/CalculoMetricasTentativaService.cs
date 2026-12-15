using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.Corrida.DTOs.Requests;
using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Modelos;

namespace Grid.Application.Modulos.Corrida.Servicos;

/// <summary>Serviço responsável pelo cálculo de tempo total, distância Haversine e velocidades da tentativa.</summary>
public sealed class CalculoMetricasTentativaService : ICalculoMetricasTentativaService
{
    private const double RaioTerraMetros = 6_371_000.0;
    private const double VelocidadeLimiarLargadaParadaKmh = 5.0;
    private const double VelocidadeAlvoZeroACemKmh = 100.0;

    public MetricasTentativaCalculadas Calcular(IReadOnlyList<PontoTelemetriaRequest> pontosTrecho)
    {
        ArgumentNullException.ThrowIfNull(pontosTrecho);

        if (pontosTrecho.Count < 2)
        {
            throw new RegraNegocioException(
                "CORRIDA.PONTOS_INSUFICIENTES",
                "São necessários ao menos 2 pontos entre largada e chegada para calcular as métricas.");
        }

        var iniciadaEm = pontosTrecho[0].RegistradoEm;
        var finalizadaEm = pontosTrecho[^1].RegistradoEm;
        var tempoTotal = finalizadaEm - iniciadaEm;

        if (tempoTotal <= TimeSpan.Zero)
        {
            throw new RegraNegocioException(
                "CORRIDA.TEMPO_INVALIDO",
                "O tempo total entre a largada e a chegada deve ser maior que zero.");
        }

        var distanciaTotalMetros = 0.0;
        var velocidadeMaximaKmh = pontosTrecho[0].VelocidadeKmh;

        for (var i = 1; i < pontosTrecho.Count; i++)
        {
            distanciaTotalMetros += CalcularDistanciaHaversineMetros(pontosTrecho[i - 1], pontosTrecho[i]);

            if (pontosTrecho[i].VelocidadeKmh > velocidadeMaximaKmh)
            {
                velocidadeMaximaKmh = pontosTrecho[i].VelocidadeKmh;
            }
        }

        var velocidadeMediaKmh = (distanciaTotalMetros / tempoTotal.TotalSeconds) * 3.6;
        var zeroACemSegundos = CalcularZeroACemSegundos(pontosTrecho);

        return new MetricasTentativaCalculadas(
            IniciadaEm: iniciadaEm,
            FinalizadaEm: finalizadaEm,
            TempoTotal: tempoTotal,
            VelocidadeMediaKmh: Math.Round(velocidadeMediaKmh, 2),
            VelocidadeMaximaKmh: Math.Round(velocidadeMaximaKmh, 2),
            ZeroACemSegundos: zeroACemSegundos,
            DistanciaPercorridaMetros: Math.Round(distanciaTotalMetros, 2));
    }

    private static double? CalcularZeroACemSegundos(IReadOnlyList<PontoTelemetriaRequest> pontos)
    {
        int? indiceInicio = pontos[0].VelocidadeKmh <= VelocidadeLimiarLargadaParadaKmh ? 0 : null;

        for (var i = 1; i < pontos.Count; i++)
        {
            var pontoAtual = pontos[i];

            if (pontoAtual.VelocidadeKmh <= VelocidadeLimiarLargadaParadaKmh)
            {
                indiceInicio = i;
                continue;
            }

            if (pontoAtual.VelocidadeKmh < VelocidadeAlvoZeroACemKmh)
                continue;

            if (!indiceInicio.HasValue)
                return null;

            var pontoAnterior = pontos[i - 1];
            var diferencaVelocidade = pontoAtual.VelocidadeKmh - pontoAnterior.VelocidadeKmh;
            var fator = diferencaVelocidade > 0
                ? (VelocidadeAlvoZeroACemKmh - pontoAnterior.VelocidadeKmh) / diferencaVelocidade
                : 1.0;

            var duracaoSegmento = pontoAtual.RegistradoEm - pontoAnterior.RegistradoEm;
            var instanteCem = pontoAnterior.RegistradoEm + TimeSpan.FromTicks((long)(duracaoSegmento.Ticks * fator));
            var tempoZeroACem = (instanteCem - pontos[indiceInicio.Value].RegistradoEm).TotalSeconds;

            return tempoZeroACem > 0 ? Math.Round(tempoZeroACem, 3) : null;
        }

        return null;
    }

    private static double CalcularDistanciaHaversineMetros(PontoTelemetriaRequest origem, PontoTelemetriaRequest destino)
    {
        var lat1 = GrausParaRadianos(origem.Latitude);
        var lat2 = GrausParaRadianos(destino.Latitude);
        var deltaLat = GrausParaRadianos(destino.Latitude - origem.Latitude);
        var deltaLon = GrausParaRadianos(destino.Longitude - origem.Longitude);

        var a = Math.Sin(deltaLat / 2.0) * Math.Sin(deltaLat / 2.0)
            + Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(deltaLon / 2.0) * Math.Sin(deltaLon / 2.0);
        var c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));

        return RaioTerraMetros * c;
    }

    private static double GrausParaRadianos(double graus) => graus * (Math.PI / 180.0);
}
