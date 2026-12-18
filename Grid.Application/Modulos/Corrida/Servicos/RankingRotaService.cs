using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.Corrida.DTOs.Responses;
using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Mappers;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Domain.Modulos.Localizacao.Repositorios;

namespace Grid.Application.Modulos.Corrida.Servicos;

/// <summary>Serviço de consulta de ranking e líder (recordista) de rotas cronometradas.</summary>
public sealed class RankingRotaService : IRankingRotaService
{
    private readonly IRotaRepository _rotaRepository;
    private readonly IRankingRotaRepository _rankingRotaRepository;

    public RankingRotaService(
        IRotaRepository rotaRepository,
        IRankingRotaRepository rankingRotaRepository)
    {
        _rotaRepository = rotaRepository;
        _rankingRotaRepository = rankingRotaRepository;
    }

    /// <inheritdoc />
    public async Task<ListaPaginadaResponse<ItemRankingRotaResponse>> ObterRankingAsync(
        Guid rotaId,
        int pagina,
        int tamanhoPagina,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        if (pagina < 1)
        {
            throw new RegraNegocioException(
                "RANKING.PAGINA_INVALIDA",
                "O número da página deve ser maior ou igual a 1.");
        }

        if (tamanhoPagina is < 1 or > 50)
        {
            throw new RegraNegocioException(
                "RANKING.TAMANHO_PAGINA_INVALIDO",
                "O tamanho da página deve estar entre 1 e 50 itens.");
        }

        var rota = await _rotaRepository.ObterPorIdAsync(rotaId, cancellationToken);
        if (rota is null || !rota.Publica)
        {
            throw new RecursoNaoEncontradoException($"Rota '{rotaId}' não encontrada.");
        }

        var resultado = await _rankingRotaRepository.ObterRankingAsync(
            rotaId,
            pagina,
            tamanhoPagina,
            classe,
            cancellationToken);

        var itens = resultado.Itens
            .Select(item => item.ParaResponse())
            .ToArray();

        var totalPaginas = resultado.TotalItens == 0
            ? 0
            : (int)Math.Ceiling((double)resultado.TotalItens / resultado.TamanhoPagina);
        var temProximaPagina = resultado.Pagina < totalPaginas;

        return new ListaPaginadaResponse<ItemRankingRotaResponse>(
            Itens: itens,
            Pagina: resultado.Pagina,
            TamanhoPagina: resultado.TamanhoPagina,
            TotalItens: resultado.TotalItens,
            TotalPaginas: totalPaginas,
            TemProximaPagina: temProximaPagina);
    }

    /// <inheritdoc />
    public async Task<LiderRotaResponse> ObterLiderAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        var rota = await _rotaRepository.ObterPorIdAsync(rotaId, cancellationToken);
        if (rota is null || !rota.Publica)
        {
            throw new RecursoNaoEncontradoException($"Rota '{rotaId}' não encontrada.");
        }

        var lider = await _rankingRotaRepository.ObterLiderAsync(rotaId, classe, cancellationToken);

        return new LiderRotaResponse(
            RotaId: rota.Id,
            NomeRota: rota.Nome,
            PossuiLider: lider is not null,
            Lider: lider?.ParaResponse());
    }
}
