using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Comum.Excecoes;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.Localizacao.Configuracoes;
using Grid.Application.Modulos.Localizacao.DTOs.Requests;
using Grid.Application.Modulos.Localizacao.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Application.Modulos.Localizacao.Mappers;
using Grid.Application.Modulos.Localizacao.Modelos;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using Microsoft.Extensions.Options;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Grid.Application.Modulos.Localizacao.Servicos;

/// <summary>Implementação do serviço de leitura e cadastro de rotas cronometradas.</summary>
public sealed class RotaService : IRotaService
{
    private static readonly GeometryFactory FabricaGeometria =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    private readonly IRotaRepository _rotaRepository;
    private readonly IServicoRoteamento _servicoRoteamento;
    private readonly IUsuarioAtual _usuarioAtual;
    private readonly RotasOpcoes _opcoes;

    public RotaService(
        IRotaRepository rotaRepository,
        IServicoRoteamento servicoRoteamento,
        IUsuarioAtual usuarioAtual,
        IOptions<RotasOpcoes> opcoes)
    {
        _rotaRepository = rotaRepository;
        _servicoRoteamento = servicoRoteamento;
        _usuarioAtual = usuarioAtual;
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

        var pilotoId = _usuarioAtual.EstaAutenticado ? _usuarioAtual.PilotoId : (Guid?)null;

        var resultado = await _rotaRepository.ListarVisiveisAsync(
            pagina,
            tamanhoPagina,
            filtroProximidade,
            pilotoId,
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

        if (rota is null || (!rota.Publica && (!_usuarioAtual.EstaAutenticado || rota.CriadoPorPilotoId != _usuarioAtual.PilotoId)))
        {
            throw new RecursoNaoEncontradoException($"Rota '{id}' não encontrada.");
        }

        return rota.ParaDetalhe();
    }

    /// <inheritdoc />
    public async Task<RotaDetalheResponse> CriarAsync(CriarRotaRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!_usuarioAtual.EstaAutenticado)
        {
            throw new UnauthorizedAccessException("Autenticação obrigatória para cadastrar uma rota.");
        }

        var pilotoId = _usuarioAtual.PilotoId;
        var nomeLimpo = ValidarTextoObrigatorio(request.Nome, 3, 120, "ROTA.NOME_INVALIDO", "O nome da rota deve ter entre 3 e 120 caracteres.");
        var descricaoLimpa = ValidarTextoOpcional(request.Descricao, 500, "ROTA.DESCRICAO_INVALIDA", "A descrição da rota deve ter no máximo 500 caracteres.");
        var nomeLocalLargada = ValidarTextoOpcional(request.NomeLocalLargada, 120, "ROTA.LOCALIDADE_INVALIDA", "O nome do local de largada deve ter no máximo 120 caracteres.");
        var nomeLocalChegada = ValidarTextoOpcional(request.NomeLocalChegada, 120, "ROTA.LOCALIDADE_INVALIDA", "O nome do local de chegada deve ter no máximo 120 caracteres.");
        var cidadeLimpa = ValidarTextoOpcional(request.Cidade, 100, "ROTA.LOCALIDADE_INVALIDA", "A cidade deve ter no máximo 100 caracteres.");
        var estadoLimpo = ValidarEstadoOpcional(request.Estado);

        ValidarPonto(request.PontoLargada, "ROTA.COORDENADAS_INVALIDAS", "As coordenadas do ponto de largada são inválidas.");
        ValidarPonto(request.PontoChegada, "ROTA.COORDENADAS_INVALIDAS", "As coordenadas do ponto de chegada são inválidas.");

        var pontosIntermediarios = request.PontosIntermediarios ?? [];
        if (pontosIntermediarios.Count > _opcoes.MaximoPontosIntermediarios)
        {
            throw new RegraNegocioException(
                "ROTA.PONTOS_INTERMEDIARIOS_INVALIDOS",
                $"A rota pode conter no máximo {_opcoes.MaximoPontosIntermediarios} pontos intermediários.");
        }

        var pontosRoteamento = new List<CoordenadaRoteamento>(pontosIntermediarios.Count + 2)
        {
            new CoordenadaRoteamento(request.PontoLargada.Latitude, request.PontoLargada.Longitude)
        };

        foreach (var ponto in pontosIntermediarios)
        {
            ValidarPonto(ponto, "ROTA.PONTOS_INTERMEDIARIOS_INVALIDOS", "As coordenadas de um ponto intermediário são inválidas.");
            pontosRoteamento.Add(new CoordenadaRoteamento(ponto.Latitude, ponto.Longitude));
        }

        pontosRoteamento.Add(new CoordenadaRoteamento(request.PontoChegada.Latitude, request.PontoChegada.Longitude));

        var resultadoRoteamento = await _servicoRoteamento.CalcularTrajetoAsync(
            pontosRoteamento,
            _opcoes.DistanciaMaximaSnapViaMetros,
            cancellationToken);

        if (!resultadoRoteamento.Sucesso)
        {
            throw new RegraNegocioException(
                resultadoRoteamento.CodigoErro ?? "ROTA.TRAJETO_INVALIDO_OU_CONTRAMAO",
                resultadoRoteamento.MensagemErro ?? "Não foi possível traçar um trajeto dirigível válido.");
        }

        var distanciaMinimaMetros = _opcoes.DistanciaMinimaKm * 1000.0;
        var distanciaMaximaMetros = _opcoes.DistanciaMaximaKm * 1000.0;
        if (resultadoRoteamento.DistanciaMetros < distanciaMinimaMetros || resultadoRoteamento.DistanciaMetros > distanciaMaximaMetros)
        {
            throw new RegraNegocioException(
                "ROTA.DISTANCIA_FORA_DO_LIMITE",
                $"A distância do trajeto deve estar entre {_opcoes.DistanciaMinimaKm} km e {_opcoes.DistanciaMaximaKm} km.");
        }

        var duplicada = await _rotaRepository.ExisteDuplicadaAsync(
            request.PontoLargada.Latitude,
            request.PontoLargada.Longitude,
            request.PontoChegada.Latitude,
            request.PontoChegada.Longitude,
            _opcoes.ToleranciaDuplicacaoMetros,
            request.Publica,
            pilotoId,
            cancellationToken);

        if (duplicada)
        {
            throw new RegraNegocioException(
                "ROTA.DUPLICADA",
                "Já existe uma rota cadastrada com pontos de largada e chegada semelhantes.");
        }

        var coordenadasTrajeto = resultadoRoteamento.Trajeto
            .Select(p => new Coordinate(p.Longitude, p.Latitude))
            .ToArray();
        var agora = DateTimeOffset.UtcNow;

        var rota = new Rota
        {
            Id = Guid.CreateVersion7(),
            CriadoPorPilotoId = pilotoId,
            Nome = nomeLimpo,
            Descricao = descricaoLimpa,
            DistanciaMetros = Math.Round((decimal)resultadoRoteamento.DistanciaMetros, 2),
            PontoLargada = FabricaGeometria.CreatePoint(new Coordinate(request.PontoLargada.Longitude, request.PontoLargada.Latitude)),
            PontoChegada = FabricaGeometria.CreatePoint(new Coordinate(request.PontoChegada.Longitude, request.PontoChegada.Latitude)),
            NomeLocalLargada = nomeLocalLargada,
            NomeLocalChegada = nomeLocalChegada,
            Trajeto = FabricaGeometria.CreateLineString(coordenadasTrajeto),
            Oficial = false,
            Publica = request.Publica,
            Cidade = cidadeLimpa,
            Estado = estadoLimpo,
            CriadoEm = agora,
            AtualizadoEm = agora
        };

        await _rotaRepository.AdicionarAsync(rota, cancellationToken);
        return rota.ParaDetalhe();
    }

    private static string ValidarTextoObrigatorio(
        string? valor,
        int minimo,
        int maximo,
        string codigoErro,
        string mensagemErro)
    {
        var limpo = valor?.Trim() ?? string.Empty;
        if (limpo.Length < minimo || limpo.Length > maximo)
        {
            throw new RegraNegocioException(codigoErro, mensagemErro);
        }

        return limpo;
    }

    private static string? ValidarTextoOpcional(
        string? valor,
        int maximo,
        string codigoErro,
        string mensagemErro)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return null;

        var limpo = valor.Trim();
        if (limpo.Length > maximo)
        {
            throw new RegraNegocioException(codigoErro, mensagemErro);
        }

        return limpo;
    }

    private static string? ValidarEstadoOpcional(string? estado)
    {
        if (string.IsNullOrWhiteSpace(estado))
            return null;

        var limpo = estado.Trim().ToUpperInvariant();
        if (limpo.Length != 2 || !char.IsLetter(limpo[0]) || !char.IsLetter(limpo[1]))
        {
            throw new RegraNegocioException(
                "ROTA.LOCALIDADE_INVALIDA",
                "O estado (UF) deve conter exatamente 2 letras.");
        }

        return limpo;
    }

    private static void ValidarPonto(PontoCoordenadaRequest? ponto, string codigoErro, string mensagemErro)
    {
        if (ponto is null
            || !double.IsFinite(ponto.Latitude)
            || !double.IsFinite(ponto.Longitude)
            || ponto.Latitude is < -90 or > 90
            || ponto.Longitude is < -180 or > 180)
        {
            throw new RegraNegocioException(codigoErro, mensagemErro);
        }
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
