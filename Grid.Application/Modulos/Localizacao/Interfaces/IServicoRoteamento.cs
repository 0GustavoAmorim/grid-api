using Grid.Application.Modulos.Localizacao.Modelos;

namespace Grid.Application.Modulos.Localizacao.Interfaces;

/// <summary>Contrato para cálculo e validação de trajetos dirigíveis em vias reais.</summary>
public interface IServicoRoteamento
{
    /// <summary>Calcula o trajeto viário entre os pontos informados validando o desvio máximo de snap às vias.</summary>
    Task<ResultadoRoteamento> CalcularTrajetoAsync(
        IReadOnlyList<CoordenadaRoteamento> pontos,
        double distanciaMaximaSnapMetros,
        CancellationToken cancellationToken);
}
