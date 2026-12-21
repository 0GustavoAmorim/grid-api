using Grid.Application.Comum.Excecoes;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.Corrida.DTOs.Requests;
using Grid.Application.Modulos.Corrida.DTOs.Responses;
using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Mappers;
using Grid.Application.Modulos.Corrida.Modelos;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;
using Grid.Domain.Modulos.Corrida.Entidades;
using Grid.Domain.Modulos.Corrida.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Grid.Application.Modulos.Corrida.Servicos;

/// <summary>Serviço responsável pela orquestração do registro e consulta de tentativas de rota.</summary>
public sealed class TentativaService : ITentativaService
{
    private static readonly GeometryFactory FabricaGeometria =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    private readonly IRotaRepository _rotaRepository;
    private readonly ITentativaRepository _tentativaRepository;
    private readonly IVerificadorCercaRotaRepository _verificadorCercaRotaRepository;
    private readonly ICalculoMetricasTentativaService _calculoMetricasService;
    private readonly IValidadorAntiTrapacaService _validadorAntiTrapacaService;
    private readonly IPilotoRepository _pilotoRepository;
    private readonly ICarroRepository _carroRepository;
    private readonly ICacheRankingRota _cacheRankingRota;
    private readonly IUsuarioAtual _usuarioAtual;

    public TentativaService(
        IRotaRepository rotaRepository,
        ITentativaRepository tentativaRepository,
        IVerificadorCercaRotaRepository verificadorCercaRotaRepository,
        ICalculoMetricasTentativaService calculoMetricasService,
        IValidadorAntiTrapacaService validadorAntiTrapacaService,
        IPilotoRepository pilotoRepository,
        ICarroRepository carroRepository,
        ICacheRankingRota cacheRankingRota,
        IUsuarioAtual usuarioAtual)
    {
        _rotaRepository = rotaRepository;
        _tentativaRepository = tentativaRepository;
        _verificadorCercaRotaRepository = verificadorCercaRotaRepository;
        _calculoMetricasService = calculoMetricasService;
        _validadorAntiTrapacaService = validadorAntiTrapacaService;
        _pilotoRepository = pilotoRepository;
        _carroRepository = carroRepository;
        _cacheRankingRota = cacheRankingRota;
        _usuarioAtual = usuarioAtual;
    }

    /// <inheritdoc />
    public async Task<TentativaResponse> RegistrarTentativaAsync(
        Guid rotaId,
        RegistrarTentativaRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!_usuarioAtual.EstaAutenticado)
        {
            throw new UnauthorizedAccessException("Autenticação obrigatória para registrar uma tentativa.");
        }

        var piloto = await _pilotoRepository.ObterPorIdAsync(_usuarioAtual.PilotoId, cancellationToken)
            ?? throw new UnauthorizedAccessException("Perfil de piloto não encontrado para o usuário autenticado.");

        if (!piloto.AceitouTermoSeguranca || piloto.VersaoTermoSeguranca != TermoSegurancaConstantes.VersaoAtual)
        {
            throw new RegraNegocioException(
                "CORRIDA.TERMO_SEGURANCA_PENDENTE",
                $"É obrigatório aceitar a versão vigente ({TermoSegurancaConstantes.VersaoAtual}) do Termo de Segurança antes de registrar tentativas.");
        }

        if (request.Pontos is null || request.Pontos.Count < 2)
        {
            throw new RegraNegocioException(
                "CORRIDA.PONTOS_INSUFICIENTES",
                "A tentativa deve conter ao menos 2 pontos de telemetria.");
        }

        var rota = await _rotaRepository.ObterPorIdAsync(rotaId, cancellationToken);

        if (rota is null || (!rota.Publica && rota.CriadoPorPilotoId != _usuarioAtual.PilotoId))
        {
            throw new RecursoNaoEncontradoException($"Rota '{rotaId}' não encontrada.");
        }

        Carro? carroSelecionado;
        if (request.CarroId.HasValue)
        {
            carroSelecionado = await _carroRepository.ObterPorIdAsync(request.CarroId.Value, cancellationToken);
            if (carroSelecionado is null || !carroSelecionado.Ativo || carroSelecionado.PilotoId != _usuarioAtual.PilotoId)
            {
                throw new RecursoNaoEncontradoException($"Carro '{request.CarroId.Value}' não encontrado na garagem do piloto.");
            }
        }
        else
        {
            carroSelecionado = await _carroRepository.ObterPrincipalPorPilotoAsync(_usuarioAtual.PilotoId, cancellationToken);
        }

        var pontosOrdenados = request.Pontos
            .OrderBy(p => p.Sequencia)
            .ToArray();

        var pontosVerificacao = new PontoVerificacaoCerca[pontosOrdenados.Length];
        for (var i = 0; i < pontosOrdenados.Length; i++)
        {
            pontosVerificacao[i] = new PontoVerificacaoCerca(
                Indice: i,
                Longitude: pontosOrdenados[i].Longitude,
                Latitude: pontosOrdenados[i].Latitude);
        }

        var passagemCercas = await _verificadorCercaRotaRepository.VerificarPassagemLargadaChegadaAsync(
            rotaId,
            pontosVerificacao,
            cancellationToken);

        if (!passagemCercas.IndiceLargada.HasValue)
        {
            throw new RegraNegocioException(
                "CORRIDA.LARGADA_NAO_DETECTADA",
                "Os pontos de telemetria não passaram pela cerca de largada da rota.");
        }

        if (!passagemCercas.IndiceChegada.HasValue)
        {
            throw new RegraNegocioException(
                "CORRIDA.CHEGADA_NAO_DETECTADA",
                "Os pontos de telemetria não passaram pela cerca de chegada após a largada.");
        }

        var indiceLargada = passagemCercas.IndiceLargada.Value;
        var indiceChegada = passagemCercas.IndiceChegada.Value;
        var pontosTrecho = pontosOrdenados[indiceLargada..(indiceChegada + 1)];

        var metricas = _calculoMetricasService.Calcular(pontosTrecho);
        var resultadoAntiTrapaca = await _validadorAntiTrapacaService.ValidarAsync(
            new ContextoAntiTrapaca(rotaId, pontosTrecho),
            cancellationToken);

        var status = resultadoAntiTrapaca.Aprovada
            ? StatusTentativa.Verificada
            : StatusTentativa.Rejeitada;
        string? motivoRejeicao = null;
        if (!resultadoAntiTrapaca.Aprovada)
        {
            var motivoCompleto = string.Join("; ", resultadoAntiTrapaca.Motivos);
            motivoRejeicao = motivoCompleto.Length > 500
                ? motivoCompleto[..500]
                : motivoCompleto;
        }

        var agora = DateTimeOffset.UtcNow;
        var tentativaId = Guid.CreateVersion7();

        var tentativa = new TentativaRota
        {
            Id = tentativaId,
            RotaId = rotaId,
            PilotoId = _usuarioAtual.PilotoId,
            CarroId = carroSelecionado?.Id,
            ClasseCarro = carroSelecionado?.Classe,
            Status = status,
            MotivoRejeicao = motivoRejeicao,
            IniciadaEm = metricas.IniciadaEm,
            FinalizadaEm = metricas.FinalizadaEm,
            TempoTotal = metricas.TempoTotal,
            VelocidadeMediaKmh = metricas.VelocidadeMediaKmh,
            VelocidadeMaximaKmh = metricas.VelocidadeMaximaKmh,
            ZeroACemSegundos = metricas.ZeroACemSegundos,
            DistanciaPercorridaMetros = metricas.DistanciaPercorridaMetros,
            Pontos = pontosTrecho.ParaEntidadePontos(tentativaId, FabricaGeometria, agora),
            CriadoEm = agora,
            AtualizadoEm = agora
        };

        await _tentativaRepository.AdicionarAsync(tentativa, cancellationToken);

        if (tentativa.Status == StatusTentativa.Verificada)
        {
            await _cacheRankingRota.InvalidarRotaAsync(rota.Id, tentativa.ClasseCarro, cancellationToken);
        }

        return tentativa.ParaResponse();
    }

    /// <inheritdoc />
    public async Task<TentativaDetalheResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var tentativa = await _tentativaRepository.ObterPorIdAsync(id, cancellationToken);

        if (tentativa is null)
        {
            throw new RecursoNaoEncontradoException($"Tentativa '{id}' não encontrada.");
        }

        return tentativa.ParaDetalheResponse();
    }
}
