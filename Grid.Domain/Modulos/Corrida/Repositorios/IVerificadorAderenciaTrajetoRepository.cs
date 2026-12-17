using Grid.Domain.Modulos.Corrida.Projecoes;

namespace Grid.Domain.Modulos.Corrida.Repositorios;

/// <summary>Contrato de verificação geoespacial em lote da aderência de pontos ao trajeto da rota.</summary>
public interface IVerificadorAderenciaTrajetoRepository
{
    /// <summary>Calcula a quantidade de pontos fora da tolerância de desvio e o maior desvio em metros em relação ao trajeto da rota.</summary>
    Task<ResultadoAderenciaTrajeto> VerificarAderenciaAsync(
        Guid rotaId,
        IReadOnlyList<PontoVerificacaoCerca> pontos,
        CancellationToken cancellationToken);
}
