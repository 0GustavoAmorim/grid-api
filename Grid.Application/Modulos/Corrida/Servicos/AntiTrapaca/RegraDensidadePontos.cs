using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Modelos;

namespace Grid.Application.Modulos.Corrida.Servicos.AntiTrapaca;

/// <summary>Regra anti-trapaça que exige densidade mínima de telemetria e ausência de lacunas longas.</summary>
public sealed class RegraDensidadePontos : IRegraAntiTrapaca
{
    private const double DensidadeMinimaPontosPorSegundo = 0.5;
    private const double LacunaMaximaPermitidaSegundos = 5.0;

    public string Nome => "DensidadePontos";

    public Task<ResultadoRegraAntiTrapaca> ValidarAsync(
        ContextoAntiTrapaca contexto,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        var pontos = contexto.PontosTrecho;
        if (pontos.Count < 2)
        {
            return Task.FromResult(new ResultadoRegraAntiTrapaca(
                Aprovada: false,
                Motivo: "Quantidade insuficiente de pontos de telemetria para validação de densidade."));
        }

        for (var i = 1; i < pontos.Count; i++)
        {
            var lacunaSegundos = (pontos[i].RegistradoEm - pontos[i - 1].RegistradoEm).TotalSeconds;
            if (lacunaSegundos > LacunaMaximaPermitidaSegundos)
            {
                return Task.FromResult(new ResultadoRegraAntiTrapaca(
                    Aprovada: false,
                    Motivo: $"Lacuna excessiva de telemetria entre os pontos {pontos[i - 1].Sequencia} e {pontos[i].Sequencia} ({lacunaSegundos:F1} s; máximo: {LacunaMaximaPermitidaSegundos:F1} s)."));
            }
        }

        var duracaoTotalSegundos = (pontos[^1].RegistradoEm - pontos[0].RegistradoEm).TotalSeconds;
        var densidadeMedia = duracaoTotalSegundos > 0 ? pontos.Count / duracaoTotalSegundos : 0.0;

        if (densidadeMedia < DensidadeMinimaPontosPorSegundo)
        {
            return Task.FromResult(new ResultadoRegraAntiTrapaca(
                Aprovada: false,
                Motivo: $"Densidade insuficiente de pontos de telemetria ({densidadeMedia:F2} ponto(s)/s; mínimo: {DensidadeMinimaPontosPorSegundo:F2} ponto/s)."));
        }

        return Task.FromResult(new ResultadoRegraAntiTrapaca(Aprovada: true, Motivo: null));
    }
}
