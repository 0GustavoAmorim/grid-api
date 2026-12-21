using System.Diagnostics.CodeAnalysis;
using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Comum.Excecoes;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.Corrida.DTOs.Responses;
using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Mappers;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Domain.Modulos.Localizacao.Repositorios;

namespace Grid.Application.Modulos.Corrida.Servicos;

/// <summary>Serviço de consulta de ranking, líder (recordista) e referência telemétrica de rotas cronometradas.</summary>
public sealed class RankingRotaService : IRankingRotaService
{
    private const int LimiteItensCacheRanking = 500;
    private const double DistanciaMinimaAmostraMetros = 10.0;

    private readonly IRotaRepository _rotaRepository;
    private readonly IRankingRotaRepository _rankingRotaRepository;
    private readonly ICacheRankingRota _cacheRankingRota;
    private readonly IUsuarioAtual _usuarioAtual;

    public RankingRotaService(
        IRotaRepository rotaRepository,
        IRankingRotaRepository rankingRotaRepository,
        ICacheRankingRota cacheRankingRota,
        IUsuarioAtual usuarioAtual)
    {
        _rotaRepository = rotaRepository;
        _rankingRotaRepository = rankingRotaRepository;
        _cacheRankingRota = cacheRankingRota;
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

        var resultado = await _cacheRankingRota.ObterRankingAsync(
            rotaId,
            pagina,
            tamanhoPagina,
            classe,
            cancellationToken);

        if (resultado is null)
        {
            resultado = await _rankingRotaRepository.ObterRankingAsync(
                rotaId,
                pagina,
                tamanhoPagina,
                classe,
                cancellationToken);

            if (resultado.TotalItens > 0)
            {
                var itensCompletos = await _rankingRotaRepository.ObterRankingCompletoParaCacheAsync(
                    rotaId,
                    classe,
                    LimiteItensCacheRanking,
                    cancellationToken);

                await _cacheRankingRota.SalvarRankingAsync(
                    rotaId,
                    classe,
                    itensCompletos,
                    resultado.TotalItens,
                    cancellationToken);
            }
        }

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

        var lider = await ObterLiderComCacheAsync(rotaId, classe, cancellationToken);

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

        var lider = await ObterLiderComCacheAsync(rotaId, classe, cancellationToken);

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

    /// <inheritdoc />
    public async Task<ReferenciaLiderRotaResponse> ObterReferenciaLiderAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        var rota = await _rotaRepository.ObterPorIdAsync(rotaId, cancellationToken);
        if (!EhRotaVisivel(rota))
        {
            throw new RecursoNaoEncontradoException($"Rota '{rotaId}' não encontrada.");
        }

        var lider = await ObterLiderComCacheAsync(rotaId, classe, cancellationToken);
        if (lider is null)
        {
            return new ReferenciaLiderRotaResponse(
                RotaId: rota.Id,
                NomeRota: rota.Nome,
                ClasseFiltro: classe,
                PossuiLider: false,
                TentativaLiderId: null,
                PilotoLiderId: null,
                ApelidoPiloto: null,
                TempoTotalSegundos: null,
                DistanciaTotalMetros: null,
                Amostras: Array.Empty<AmostraReferenciaLiderResponse>());
        }

        var pontos = await _rankingRotaRepository.ObterPontosTelemetriaTentativaAsync(
            lider.TentativaId,
            cancellationToken);

        var (amostras, distanciaTotal) = GerarAmostrasComDownsampling(pontos);

        return new ReferenciaLiderRotaResponse(
            RotaId: rota.Id,
            NomeRota: rota.Nome,
            ClasseFiltro: classe,
            PossuiLider: true,
            TentativaLiderId: lider.TentativaId,
            PilotoLiderId: lider.PilotoId,
            ApelidoPiloto: lider.ApelidoPiloto,
            TempoTotalSegundos: Math.Round(lider.TempoTotal.TotalSeconds, 3),
            DistanciaTotalMetros: Math.Round(distanciaTotal, 2),
            Amostras: amostras);
    }

    private async Task<ItemRankingRotaLeitura?> ObterLiderComCacheAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        var lider = await _cacheRankingRota.ObterLiderAsync(rotaId, classe, cancellationToken);
        if (lider is not null)
            return lider;

        lider = await _rankingRotaRepository.ObterLiderAsync(rotaId, classe, cancellationToken);
        if (lider is not null)
        {
            var itensCompletos = await _rankingRotaRepository.ObterRankingCompletoParaCacheAsync(
                rotaId,
                classe,
                LimiteItensCacheRanking,
                cancellationToken);

            await _cacheRankingRota.SalvarRankingAsync(
                rotaId,
                classe,
                itensCompletos,
                itensCompletos.Count,
                cancellationToken);
        }

        return lider;
    }

    private static (IReadOnlyList<AmostraReferenciaLiderResponse> Amostras, double DistanciaTotalMetros)
        GerarAmostrasComDownsampling(IReadOnlyList<PontoTelemetriaLeitura> pontos)
    {
        if (pontos.Count == 0)
            return (Array.Empty<AmostraReferenciaLiderResponse>(), 0.0);

        var amostras = new List<AmostraReferenciaLiderResponse>(pontos.Count);
        var primeiroTimestamp = pontos[0].Timestamp;
        var distanciaAcumulada = 0.0;
        var ultimaDistanciaEmitida = 0.0;

        for (var i = 0; i < pontos.Count; i++)
        {
            if (i > 0)
            {
                distanciaAcumulada += DistanciaGeograficaHelper.CalcularDistanciaHaversineMetros(
                    pontos[i - 1].Latitude,
                    pontos[i - 1].Longitude,
                    pontos[i].Latitude,
                    pontos[i].Longitude);
            }

            var ehPrimeiro = i == 0;
            var ehUltimo = i == pontos.Count - 1;
            var atingiuDistanciaMinima = (distanciaAcumulada - ultimaDistanciaEmitida) >= DistanciaMinimaAmostraMetros;

            if (ehPrimeiro || ehUltimo || atingiuDistanciaMinima)
            {
                ultimaDistanciaEmitida = distanciaAcumulada;
                var tempoDecorrido = Math.Max(0.0, (pontos[i].Timestamp - primeiroTimestamp).TotalSeconds);

                amostras.Add(new AmostraReferenciaLiderResponse(
                    DistanciaAcumuladaMetros: Math.Round(distanciaAcumulada, 2),
                    TempoDecorridoSegundos: Math.Round(tempoDecorrido, 3),
                    VelocidadeKmh: Math.Round(pontos[i].VelocidadeKmh, 1)));
            }
        }

        return (amostras, distanciaAcumulada);
    }

    private bool EhRotaVisivel([NotNullWhen(true)] Grid.Domain.Modulos.Localizacao.Entidades.Rota? rota)
    {
        return rota is not null
            && (rota.Publica || (_usuarioAtual.EstaAutenticado && rota.CriadoPorPilotoId == _usuarioAtual.PilotoId));
    }
}
