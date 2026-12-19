using System.Diagnostics.CodeAnalysis;
using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Comum.Excecoes;
using Grid.Application.Comum.Interfaces;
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
    private readonly IUsuarioAtual _usuarioAtual;

    public RankingRotaService(
        IRotaRepository rotaRepository,
        IRankingRotaRepository rankingRotaRepository,
        IUsuarioAtual usuarioAtual)
    {
        _rotaRepository = rotaRepository;
        _rankingRotaRepository = rankingRotaRepository;
        _usuarioAtual = usuarioAtual;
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
        if (!EhRotaVisivel(rota))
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
        if (!EhRotaVisivel(rota))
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

    /// <inheritdoc />
    public async Task<MinhasMelhoresTentativasResponse> ObterMinhasMelhoresTentativasAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        if (!_usuarioAtual.EstaAutenticado)
        {
            throw new UnauthorizedAccessException("Autenticação obrigatória.");
        }

        var rota = await _rotaRepository.ObterPorIdAsync(rotaId, cancellationToken);
        if (!EhRotaVisivel(rota))
        {
            throw new RecursoNaoEncontradoException($"Rota '{rotaId}' não encontrada.");
        }

        var pilotoId = _usuarioAtual.PilotoId;
        var melhores = await _rankingRotaRepository.ObterMelhoresTentativasPilotoAsync(
            rotaId,
            pilotoId,
            classe,
            3,
            cancellationToken);

        var lider = await _rankingRotaRepository.ObterLiderAsync(rotaId, classe, cancellationToken);

        double? tempoLiderSegundos = lider is not null
            ? Math.Round(lider.TempoTotal.TotalSeconds, 3)
            : null;

        var ehLiderAtual = lider is not null
            && melhores.Count > 0
            && lider.PilotoId == pilotoId;

        double? deltaParaLiderSegundos = null;
        if (lider is not null && melhores.Count > 0)
        {
            deltaParaLiderSegundos = ehLiderAtual
                ? 0.0
                : Math.Round(Math.Max(0.0, (melhores[0].TempoTotal - lider.TempoTotal).TotalSeconds), 3);
        }

        return new MinhasMelhoresTentativasResponse(
            RotaId: rota!.Id,
            NomeRota: rota.Nome,
            ClasseFiltro: classe,
            TempoLiderSegundos: tempoLiderSegundos,
            DeltaParaLiderSegundos: deltaParaLiderSegundos,
            EhLiderAtual: ehLiderAtual,
            MelhoresTentativas: melhores
                .Select(m => m.ParaMelhorTentativaResponse())
                .ToArray());
    }

    private bool EhRotaVisivel([NotNullWhen(true)] Grid.Domain.Modulos.Localizacao.Entidades.Rota? rota)
    {
        return rota is not null
            && (rota.Publica || (_usuarioAtual.EstaAutenticado && rota.CriadoPorPilotoId == _usuarioAtual.PilotoId));
    }
}
