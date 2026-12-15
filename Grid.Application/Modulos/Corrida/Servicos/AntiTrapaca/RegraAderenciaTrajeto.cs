using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Modelos;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Domain.Modulos.Corrida.Repositorios;

namespace Grid.Application.Modulos.Corrida.Servicos.AntiTrapaca;

/// <summary>Regra anti-trapaça que verifica se todos os pontos permaneceram dentro da tolerância do trajeto oficial.</summary>
public sealed class RegraAderenciaTrajeto : IRegraAntiTrapaca
{
    private readonly IVerificadorAderenciaTrajetoRepository _verificadorAderenciaRepository;

    public RegraAderenciaTrajeto(IVerificadorAderenciaTrajetoRepository verificadorAderenciaRepository)
    {
        _verificadorAderenciaRepository = verificadorAderenciaRepository;
    }

    public string Nome => "AderenciaTrajeto";

    public async Task<ResultadoRegraAntiTrapaca> ValidarAsync(
        ContextoAntiTrapaca contexto,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        var pontos = new PontoVerificacaoCerca[contexto.PontosTrecho.Count];
        for (var i = 0; i < contexto.PontosTrecho.Count; i++)
        {
            var ponto = contexto.PontosTrecho[i];
            pontos[i] = new PontoVerificacaoCerca(i, ponto.Longitude, ponto.Latitude);
        }

        var resultado = await _verificadorAderenciaRepository.VerificarAderenciaAsync(
            contexto.RotaId,
            pontos,
            cancellationToken);

        if (resultado.QuantidadePontosFora > 0)
        {
            return new ResultadoRegraAntiTrapaca(
                Aprovada: false,
                Motivo: $"Desvio do trajeto oficial detectado ({resultado.QuantidadePontosFora} ponto(s) fora da tolerância; maior desvio: {resultado.MaiorDesvioMetros:F1} m).");
        }

        return new ResultadoRegraAntiTrapaca(Aprovada: true, Motivo: null);
    }
}
