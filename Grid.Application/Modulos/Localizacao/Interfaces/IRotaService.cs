using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.DTOs.Responses;

namespace Grid.Application.Modulos.Localizacao.Interfaces;

/// <summary>Serviço de consulta de rotas cronometradas públicas.</summary>
public interface IRotaService
{
    /// <summary>Lista as rotas públicas disponíveis de forma paginada, com filtro opcional por proximidade geográfica.</summary>
    Task<ListaPaginadaResponse<RotaResumoResponse>> ListarPublicasAsync(
        int pagina,
        int tamanhoPagina,
        double? latitude,
        double? longitude,
        double? raioKm,
        CancellationToken cancellationToken);

    /// <summary>Obtém os detalhes completos de uma rota pública pelo seu identificador.</summary>
    Task<RotaDetalheResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
}
