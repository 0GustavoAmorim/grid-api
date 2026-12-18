using Grid.Domain.Modulos.Corrida.Projecoes;

namespace Grid.Domain.Modulos.Corrida.Repositorios;

/// <summary>Contrato de verificação geoespacial em lote da passagem de pontos pelas cercas de largada e chegada de uma rota.</summary>
public interface IVerificadorCercaRotaRepository
{
    /// <summary>Identifica os menores índices de entrada nas cercas de largada e chegada (após a largada) para a rota informada.</summary>
    Task<ResultadoPassagemCercas> VerificarPassagemLargadaChegadaAsync(
        Guid rotaId,
        IReadOnlyList<PontoVerificacaoCerca> pontos,
        CancellationToken cancellationToken);
}
