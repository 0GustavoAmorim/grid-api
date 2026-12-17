using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Modelos;

namespace Grid.Application.Modulos.Corrida.Servicos.AntiTrapaca;

/// <summary>Regra anti-trapaça que detecta saltos impossíveis de GPS acima de 400 km/h entre pontos consecutivos.</summary>
public sealed class RegraSaltoGps : IRegraAntiTrapaca
{
    private const double VelocidadeMaximaPermitidaKmh = 400.0;
    private const double DeslocamentoInstantaneoMaximoMetros = 10.0;

    public string Nome => "SaltoGps";

    public Task<ResultadoRegraAntiTrapaca> ValidarAsync(
        ContextoAntiTrapaca contexto,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        var pontos = contexto.PontosTrecho;
        for (var i = 1; i < pontos.Count; i++)
        {
            var anterior = pontos[i - 1];
            var atual = pontos[i];
            var distanciaMetros = DistanciaGeograficaHelper.CalcularDistanciaHaversineMetros(anterior, atual);
            var deltaSegundos = (atual.RegistradoEm - anterior.RegistradoEm).TotalSeconds;

            if (deltaSegundos <= 0)
            {
                if (distanciaMetros > DeslocamentoInstantaneoMaximoMetros)
                {
                    return Task.FromResult(new ResultadoRegraAntiTrapaca(
                        Aprovada: false,
                        Motivo: $"Salto de GPS detectado entre os pontos {anterior.Sequencia} e {atual.Sequencia} (deslocamento de {distanciaMetros:F1} m sem intervalo de tempo)."));
                }

                continue;
            }

            var velocidadeImplicitaKmh = (distanciaMetros / deltaSegundos) * 3.6;
            if (velocidadeImplicitaKmh > VelocidadeMaximaPermitidaKmh)
            {
                return Task.FromResult(new ResultadoRegraAntiTrapaca(
                    Aprovada: false,
                    Motivo: $"Salto de GPS detectado entre os pontos {anterior.Sequencia} e {atual.Sequencia} ({velocidadeImplicitaKmh:F1} km/h; limite: {VelocidadeMaximaPermitidaKmh:F0} km/h)."));
            }
        }

        return Task.FromResult(new ResultadoRegraAntiTrapaca(Aprovada: true, Motivo: null));
    }
}
