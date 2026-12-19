using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.Localizacao.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Application.Modulos.Localizacao.Mappers;
using Grid.Domain.Modulos.Localizacao.Repositorios;

namespace Grid.Application.Modulos.Localizacao.Servicos;

/// <summary>Implementação do serviço de leitura de rotas cronometradas.</summary>
public sealed class RotaService : IRotaService
{
    private readonly IRotaRepository _rotaRepository;

    public RotaService(IRotaRepository rotaRepository)
    {
        _rotaRepository = rotaRepository;
    }

    /// <inheritdoc />
    public async Task<ListaPaginadaResponse<RotaResumoResponse>> ListarPublicasAsync(
        int pagina,
        int tamanhoPagina,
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

        var resultado = await _rotaRepository.ListarPublicasAsync(
            pagina,
            tamanhoPagina,
            filtroProximidade: null,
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
}
