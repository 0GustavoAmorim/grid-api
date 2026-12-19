using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.DTOs.Requests;
using Grid.Application.Modulos.Localizacao.DTOs.Responses;

namespace Grid.Application.Modulos.Localizacao.Interfaces;

/// <summary>Serviço de consulta e cadastro de rotas cronometradas.</summary>
public interface IRotaService
{
    /// <summary>Lista as rotas visíveis ao piloto (públicas e privadas do próprio piloto) de forma paginada.</summary>
    Task<ListaPaginadaResponse<RotaResumoResponse>> ListarPublicasAsync(
        int pagina,
        int tamanhoPagina,
        double? latitude,
        double? longitude,
        double? raioKm,
        CancellationToken cancellationToken);

    /// <summary>Obtém os detalhes completos de uma rota visível ao piloto pelo seu identificador.</summary>
    Task<RotaDetalheResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Cadastra uma nova rota pública ou privada após validação de trajeto viário e duplicidade.</summary>
    Task<RotaDetalheResponse> CriarAsync(CriarRotaRequest request, CancellationToken cancellationToken);
}
