using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.Localizacao.Configuracoes;
using Grid.Application.Modulos.Localizacao.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Application.Modulos.Localizacao.Mappers;
using Grid.Domain.Modulos.Localizacao.Projecoes;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using Microsoft.Extensions.Options;

namespace Grid.Application.Modulos.Localizacao.Servicos;

/// <summary>Implementação do serviço de leitura de rotas cronometradas.</summary>
public sealed class RotaService : IRotaService
{
    private readonly IRotaRepository _rotaRepository;
    private readonly RotasOpcoes _opcoes;

    public RotaService(
        IRotaRepository rotaRepository,
        IOptions<RotasOpcoes> opcoes)
    {
        _rotaRepository = rotaRepository;
        _opcoes = opcoes.Value;
    }

    /// <inheritdoc />
    public async Task<ListaPaginadaResponse<RotaResumoResponse>> ListarPublicasAsync(
        int pagina,
        int tamanhoPagina,
        double? latitude,
        double? longitude,
        double? raioKm,
        CancellationToken cancellationToken)
    {
        if (pagina < 1)
        {
            throw new RegraNegocioException(
                "ROTA.PAGINA_INVALIDA",
                "O número da página deve ser maior ou igual a 1.");
        }

        if (tamanhoPagina is < 1 or > 50)
        {
            throw new RegraNegocioException(
                "ROTA.TAMANHO_PAGINA_INVALIDO",
                "O tamanho da página deve estar entre 1 e 50 itens.");
        }

        var filtroProximidade = CriarFiltroProximidade(latitude, longitude, raioKm);

        var resultado = await _rotaRepository.ListarVisiveisAsync(
            pagina,
            tamanhoPagina,
            filtroProximidade,
            pilotoId: null,
            cancellationToken);
        var itens = resultado.Itens
            .Select(rota => rota.ParaResumo())
            .ToArray();

        var totalPaginas = resultado.TotalItens == 0
            ? 0
            : (int)Math.Ceiling((double)resultado.TotalItens / resultado.TamanhoPagina);
        var temProximaPagina = resultado.Pagina < totalPaginas;

        return new ListaPaginadaResponse<RotaResumoResponse>(
            Itens: itens,
            Pagina: resultado.Pagina,
            TamanhoPagina: resultado.TamanhoPagina,
            TotalItens: resultado.TotalItens,
            TotalPaginas: totalPaginas,
            TemProximaPagina: temProximaPagina);
    }

    /// <inheritdoc />
    public async Task<RotaDetalheResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var rota = await _rotaRepository.ObterPorIdAsync(id, cancellationToken);

        if (rota is null || !rota.Publica)
        {
            throw new RecursoNaoEncontradoException($"Rota '{id}' não encontrada.");
        }

        return rota.ParaDetalhe();
    }

    private FiltroRotasProximas? CriarFiltroProximidade(double? latitude, double? longitude, double? raioKm)
    {
        if (!latitude.HasValue && !longitude.HasValue && !raioKm.HasValue)
            return null;

        if (!latitude.HasValue || !longitude.HasValue)
        {
            throw new RegraNegocioException(
                "ROTA.COORDENADAS_INCOMPLETAS",
                "Informe latitude e longitude para buscar rotas próximas.");
        }

        if (!double.IsFinite(latitude.Value) || latitude.Value is < -90 or > 90)
        {
            throw new RegraNegocioException(
                "ROTA.LATITUDE_INVALIDA",
                "A latitude deve estar entre -90 e 90 graus.");
        }

        if (!double.IsFinite(longitude.Value) || longitude.Value is < -180 or > 180)
        {
            throw new RegraNegocioException(
                "ROTA.LONGITUDE_INVALIDA",
                "A longitude deve estar entre -180 e 180 graus.");
        }

        if (!raioKm.HasValue)
        {
            throw new RegraNegocioException(
                "ROTA.RAIO_OBRIGATORIO",
                "Informe o raio de busca em quilômetros para localizar rotas próximas.");
        }

        if (!double.IsFinite(raioKm.Value)
            || raioKm.Value < _opcoes.RaioMinimoBuscaKm
            || raioKm.Value > _opcoes.RaioMaximoBuscaKm)
        {
            throw new RegraNegocioException(
                "ROTA.RAIO_FORA_DO_LIMITE",
                $"O raio de busca deve estar entre {_opcoes.RaioMinimoBuscaKm} km e {_opcoes.RaioMaximoBuscaKm} km.");
        }

        return new FiltroRotasProximas(latitude.Value, longitude.Value, raioKm.Value * 1000.0);
    }
}
