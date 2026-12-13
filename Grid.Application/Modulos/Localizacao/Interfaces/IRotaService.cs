using Grid.Application.Modulos.Localizacao.DTOs.Responses;

namespace Grid.Application.Modulos.Localizacao.Interfaces;

/// <summary>Serviço de consulta de rotas cronometradas públicas.</summary>
public interface IRotaService
{
    /// <summary>Lista todas as rotas públicas disponíveis ordenadas por oficiais e nome.</summary>
    Task<IReadOnlyList<RotaResumoResponse>> ListarPublicasAsync(CancellationToken cancellationToken);

    /// <summary>Obtém os detalhes completos de uma rota pública pelo seu identificador.</summary>
    Task<RotaDetalheResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
}
