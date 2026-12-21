using Grid.Application.Comum.Excecoes;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.Corrida.DTOs.Requests;
using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Modelos;
using Grid.Application.Modulos.Corrida.Servicos;
using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;
using Grid.Domain.Modulos.Corrida.Entidades;
using Grid.Domain.Modulos.Corrida.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class TentativaServiceTests
{
    private static readonly GeometryFactory FabricaGeometria =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    [Fact]
    public async Task RegistrarTentativaAsync_DeveRecortarTrechoEntreLargadaEChegadaECalcularMetricas()
    {
        var rotaId = Guid.Parse("11111111-1111-4111-8111-111111111101");
        var pilotoId = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa");
        var t0 = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);

        var request = new RegistrarTentativaRequest(
        [
            new PontoTelemetriaRequest(1, -46.69600, -23.70000, 10.0, 180.0, null, null, t0),
            new PontoTelemetriaRequest(2, -46.69725, -23.70110, 0.0, 200.0, null, null, t0.AddSeconds(5)),
            new PontoTelemetriaRequest(3, -46.69860, -23.70245, 110.0, 215.0, null, null, t0.AddSeconds(13)),
            new PontoTelemetriaRequest(4, -46.69295, -23.70615, 150.0, 140.0, null, null, t0.AddSeconds(35)),
            new PontoTelemetriaRequest(5, -46.69100, -23.70700, 60.0, 140.0, null, null, t0.AddSeconds(42))
        ]);

        var rotaRepo = new RotaRepositoryFalso(CriarRotaPublica(rotaId, publica: true));
        var tentativaRepo = new TentativaRepositoryFalso();
        var verificadorRepo = new VerificadorCercaFalso(new ResultadoPassagemCercas(IndiceLargada: 1, IndiceChegada: 3));
        var metricasService = new CalculoMetricasTentativaService();
        var usuarioAtual = new UsuarioAtualFalso(pilotoId, estaAutenticado: true);

        var cacheFalso = new CacheRankingFalso();

        var service = new TentativaService(
            rotaRepo,
            tentativaRepo,
            verificadorRepo,
            metricasService,
            new ValidadorAntiTrapacaFalso(new ResultadoAntiTrapaca(true, [])),
            new PilotoRepositoryFalso(CriarPilotoComTermo(pilotoId, aceitouTermo: true, TermoSegurancaConstantes.VersaoAtual)),
            new CarroRepositoryFalso(),
            cacheFalso,
            usuarioAtual);

        var resposta = await service.RegistrarTentativaAsync(rotaId, request, CancellationToken.None);

        Assert.Equal(rotaId, resposta.RotaId);
        Assert.Equal(pilotoId, resposta.PilotoId);
        Assert.Equal(StatusTentativa.Verificada, resposta.Status);
        Assert.Null(resposta.MotivoRejeicao);
        Assert.Equal(3, resposta.QuantidadePontos);
        Assert.Equal(t0.AddSeconds(5), resposta.IniciadaEm);
        Assert.Equal(t0.AddSeconds(35), resposta.FinalizadaEm);
        Assert.Equal(TimeSpan.FromSeconds(30), resposta.TempoTotal);
        Assert.Equal(150.0, resposta.VelocidadeMaximaKmh);
        Assert.NotNull(tentativaRepo.UltimaAdicionada);
        Assert.Equal(3, tentativaRepo.UltimaAdicionada.Pontos.Count);
        Assert.Equal(1, cacheFalso.ChamadasInvalidar);
        Assert.Equal(rotaId, cacheFalso.UltimaRotaInvalidada);
    }

    [Fact]
    public async Task RegistrarTentativaAsync_DeveSalvarComoRejeitadaComMotivo_QuandoAntiTrapacaReprovar()
    {
        var rotaId = Guid.Parse("11111111-1111-4111-8111-111111111101");
        var pilotoId = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa");

        var rotaRepo = new RotaRepositoryFalso(CriarRotaPublica(rotaId, publica: true));
        var tentativaRepo = new TentativaRepositoryFalso();
        var verificadorRepo = new VerificadorCercaFalso(new ResultadoPassagemCercas(IndiceLargada: 0, IndiceChegada: 1));
        var validadorFalso = new ValidadorAntiTrapacaFalso(
            new ResultadoAntiTrapaca(false, ["Desvio do trajeto", "Salto de GPS"]));

        var cacheFalso = new CacheRankingFalso();

        var service = new TentativaService(
            rotaRepo,
            tentativaRepo,
            verificadorRepo,
            new CalculoMetricasTentativaService(),
            validadorFalso,
            new PilotoRepositoryFalso(CriarPilotoComTermo(pilotoId, aceitouTermo: true, TermoSegurancaConstantes.VersaoAtual)),
            new CarroRepositoryFalso(),
            cacheFalso,
            new UsuarioAtualFalso(pilotoId, estaAutenticado: true));

        var resposta = await service.RegistrarTentativaAsync(rotaId, CriarRequestMinimo(), CancellationToken.None);

        Assert.Equal(StatusTentativa.Rejeitada, resposta.Status);
        Assert.Equal("Desvio do trajeto; Salto de GPS", resposta.MotivoRejeicao);
        Assert.NotNull(tentativaRepo.UltimaAdicionada);
        Assert.Equal(StatusTentativa.Rejeitada, tentativaRepo.UltimaAdicionada.Status);
        Assert.Equal("Desvio do trajeto; Salto de GPS", tentativaRepo.UltimaAdicionada.MotivoRejeicao);
        Assert.Equal(0, cacheFalso.ChamadasInvalidar);
    }

    [Fact]
    public async Task RegistrarTentativaAsync_DeveLancarUnauthorizedAccessException_QuandoNaoAutenticado()
    {
        var service = CriarService(estaAutenticado: false, rota: CriarRotaPublica(Guid.NewGuid(), true), new ResultadoPassagemCercas(0, 1));
        var request = CriarRequestMinimo();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.RegistrarTentativaAsync(Guid.NewGuid(), request, CancellationToken.None));
    }

    [Fact]
    public async Task RegistrarTentativaAsync_DeveLancarRecursoNaoEncontradoException_QuandoRotaNaoForPublica()
    {
        var rotaId = Guid.NewGuid();
        var service = CriarService(estaAutenticado: true, rota: CriarRotaPublica(rotaId, false), new ResultadoPassagemCercas(0, 1));
        var request = CriarRequestMinimo();

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => service.RegistrarTentativaAsync(rotaId, request, CancellationToken.None));
    }

    [Fact]
    public async Task RegistrarTentativaAsync_DeveLancarRegraNegocioException_QuandoLargadaNaoForDetectada()
    {
        var rotaId = Guid.NewGuid();
        var service = CriarService(estaAutenticado: true, rota: CriarRotaPublica(rotaId, true), new ResultadoPassagemCercas(null, null));
        var request = CriarRequestMinimo();

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.RegistrarTentativaAsync(rotaId, request, CancellationToken.None));

        Assert.Equal("CORRIDA.LARGADA_NAO_DETECTADA", ex.Codigo);
    }

    [Fact]
    public async Task RegistrarTentativaAsync_DeveLancarRegraNegocioException_QuandoChegadaNaoForDetectada()
    {
        var rotaId = Guid.NewGuid();
        var service = CriarService(estaAutenticado: true, rota: CriarRotaPublica(rotaId, true), new ResultadoPassagemCercas(0, null));
        var request = CriarRequestMinimo();

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.RegistrarTentativaAsync(rotaId, request, CancellationToken.None));

        Assert.Equal("CORRIDA.CHEGADA_NAO_DETECTADA", ex.Codigo);
    }

    [Fact]
    public async Task RegistrarTentativaAsync_DeveUsarCarroPrincipalEGravarSnapshotDeClasse()
    {
        var pilotoId = Guid.NewGuid();
        var rotaId = Guid.NewGuid();
        var carroPrincipal = new Carro
        {
            Id = Guid.NewGuid(),
            PilotoId = pilotoId,
            Marca = "Honda",
            Modelo = "Civic Si",
            Classe = ClasseCarro.B,
            Principal = true,
            Ativo = true
        };
        var tentativaRepo = new TentativaRepositoryFalso();

        var cacheFalso = new CacheRankingFalso();

        var service = new TentativaService(
            new RotaRepositoryFalso(CriarRotaPublica(rotaId, publica: true)),
            tentativaRepo,
            new VerificadorCercaFalso(new ResultadoPassagemCercas(0, 1)),
            new CalculoMetricasTentativaService(),
            new ValidadorAntiTrapacaFalso(new ResultadoAntiTrapaca(true, [])),
            new PilotoRepositoryFalso(CriarPilotoComTermo(pilotoId, aceitouTermo: true, TermoSegurancaConstantes.VersaoAtual)),
            new CarroRepositoryFalso(carroPrincipal),
            cacheFalso,
            new UsuarioAtualFalso(pilotoId, estaAutenticado: true));

        var resposta = await service.RegistrarTentativaAsync(rotaId, CriarRequestMinimo(), CancellationToken.None);

        Assert.Equal(carroPrincipal.Id, resposta.CarroId);
        Assert.Equal(ClasseCarro.B, resposta.ClasseCarro);
        Assert.Equal(carroPrincipal.Id, tentativaRepo.UltimaAdicionada?.CarroId);
        Assert.Equal(ClasseCarro.B, tentativaRepo.UltimaAdicionada?.ClasseCarro);
        Assert.Equal(ClasseCarro.B, cacheFalso.UltimaClasseInvalidada);
    }

    [Fact]
    public async Task RegistrarTentativaAsync_DeveLancarRecursoNaoEncontrado_QuandoCarroPertencerAOutroPiloto()
    {
        var pilotoId = Guid.NewGuid();
        var outroPilotoId = Guid.NewGuid();
        var rotaId = Guid.NewGuid();
        var carroOutroPiloto = new Carro
        {
            Id = Guid.NewGuid(),
            PilotoId = outroPilotoId,
            Marca = "Porsche",
            Modelo = "911 GT3",
            Classe = ClasseCarro.S,
            Ativo = true
        };

        var service = new TentativaService(
            new RotaRepositoryFalso(CriarRotaPublica(rotaId, publica: true)),
            new TentativaRepositoryFalso(),
            new VerificadorCercaFalso(new ResultadoPassagemCercas(0, 1)),
            new CalculoMetricasTentativaService(),
            new ValidadorAntiTrapacaFalso(new ResultadoAntiTrapaca(true, [])),
            new PilotoRepositoryFalso(CriarPilotoComTermo(pilotoId, aceitouTermo: true, TermoSegurancaConstantes.VersaoAtual)),
            new CarroRepositoryFalso(carroOutroPiloto),
            new CacheRankingFalso(),
            new UsuarioAtualFalso(pilotoId, estaAutenticado: true));

        var request = CriarRequestMinimo() with { CarroId = carroOutroPiloto.Id };

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => service.RegistrarTentativaAsync(rotaId, request, CancellationToken.None));
    }

    [Fact]
    public async Task RegistrarTentativaAsync_DeveLancarRegraNegocioException_QuandoTermoSegurancaEstiverPendente()
    {
        var pilotoId = Guid.NewGuid();
        var rotaId = Guid.NewGuid();
        var service = new TentativaService(
            new RotaRepositoryFalso(CriarRotaPublica(rotaId, publica: true)),
            new TentativaRepositoryFalso(),
            new VerificadorCercaFalso(new ResultadoPassagemCercas(0, 1)),
            new CalculoMetricasTentativaService(),
            new ValidadorAntiTrapacaFalso(new ResultadoAntiTrapaca(true, [])),
            new PilotoRepositoryFalso(CriarPilotoComTermo(pilotoId, aceitouTermo: false, versao: null)),
            new CarroRepositoryFalso(),
            new CacheRankingFalso(),
            new UsuarioAtualFalso(pilotoId, estaAutenticado: true));

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.RegistrarTentativaAsync(rotaId, CriarRequestMinimo(), CancellationToken.None));

        Assert.Equal("CORRIDA.TERMO_SEGURANCA_PENDENTE", ex.Codigo);
    }

    [Fact]
    public async Task ObterPorIdAsync_DeveLancarRecursoNaoEncontradoException_QuandoTentativaNaoExistir()
    {
        var service = CriarService(estaAutenticado: true, rota: null, new ResultadoPassagemCercas(null, null));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => service.ObterPorIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task RegistrarTentativaAsync_DevePermitirCriadorEmRotaPrivadaERecusarTerceiro_AntiIdor()
    {
        var criadorId = Guid.NewGuid();
        var terceiroId = Guid.NewGuid();
        var rotaId = Guid.NewGuid();
        var rotaPrivada = CriarRotaPublica(rotaId, publica: false, criadoPorPilotoId: criadorId);

        var serviceCriador = new TentativaService(
            new RotaRepositoryFalso(rotaPrivada),
            new TentativaRepositoryFalso(),
            new VerificadorCercaFalso(new ResultadoPassagemCercas(0, 1)),
            new CalculoMetricasTentativaService(),
            new ValidadorAntiTrapacaFalso(new ResultadoAntiTrapaca(true, [])),
            new PilotoRepositoryFalso(CriarPilotoComTermo(criadorId, aceitouTermo: true, TermoSegurancaConstantes.VersaoAtual)),
            new CarroRepositoryFalso(),
            new CacheRankingFalso(),
            new UsuarioAtualFalso(criadorId, estaAutenticado: true));

        var resposta = await serviceCriador.RegistrarTentativaAsync(rotaId, CriarRequestMinimo(), CancellationToken.None);
        Assert.Equal(rotaId, resposta.RotaId);

        var serviceTerceiro = new TentativaService(
            new RotaRepositoryFalso(rotaPrivada),
            new TentativaRepositoryFalso(),
            new VerificadorCercaFalso(new ResultadoPassagemCercas(0, 1)),
            new CalculoMetricasTentativaService(),
            new ValidadorAntiTrapacaFalso(new ResultadoAntiTrapaca(true, [])),
            new PilotoRepositoryFalso(CriarPilotoComTermo(terceiroId, aceitouTermo: true, TermoSegurancaConstantes.VersaoAtual)),
            new CarroRepositoryFalso(),
            new CacheRankingFalso(),
            new UsuarioAtualFalso(terceiroId, estaAutenticado: true));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => serviceTerceiro.RegistrarTentativaAsync(rotaId, CriarRequestMinimo(), CancellationToken.None));
    }

    private static TentativaService CriarService(
        bool estaAutenticado,
        Rota? rota,
        ResultadoPassagemCercas resultadoCercas)
    {
        var pilotoId = Guid.NewGuid();
        return new TentativaService(
            new RotaRepositoryFalso(rota),
            new TentativaRepositoryFalso(),
            new VerificadorCercaFalso(resultadoCercas),
            new CalculoMetricasTentativaService(),
            new ValidadorAntiTrapacaFalso(new ResultadoAntiTrapaca(true, [])),
            new PilotoRepositoryFalso(CriarPilotoComTermo(pilotoId, aceitouTermo: true, TermoSegurancaConstantes.VersaoAtual)),
            new CarroRepositoryFalso(),
            new CacheRankingFalso(),
            new UsuarioAtualFalso(pilotoId, estaAutenticado));
    }

    private static Piloto CriarPilotoComTermo(Guid pilotoId, bool aceitouTermo, string? versao)
        => new Piloto
        {
            Id = pilotoId,
            UsuarioId = Guid.NewGuid(),
            Apelido = "PilotoTeste",
            ApelidoNormalizado = "PILOTOTESTE",
            AceitouTermoSeguranca = aceitouTermo,
            VersaoTermoSeguranca = versao,
            TermoSegurancaAceitoEm = aceitouTermo ? DateTimeOffset.UtcNow : null,
            CriadoEm = DateTimeOffset.UtcNow,
            AtualizadoEm = DateTimeOffset.UtcNow
        };

    private static RegistrarTentativaRequest CriarRequestMinimo()
    {
        var t0 = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        return new RegistrarTentativaRequest(
        [
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 0.0, 200.0, null, null, t0),
            new PontoTelemetriaRequest(2, -46.69295, -23.70615, 100.0, 140.0, null, null, t0.AddSeconds(20))
        ]);
    }

    private static Rota CriarRotaPublica(Guid id, bool publica, Guid? criadoPorPilotoId = null)
    {
        var coordenadas = new[]
        {
            new Coordinate(-46.69725, -23.70110),
            new Coordinate(-46.69295, -23.70615)
        };

        return new Rota
        {
            Id = id,
            Nome = "Rota Teste",
            DistanciaMetros = 1000m,
            PontoLargada = FabricaGeometria.CreatePoint(coordenadas[0]),
            PontoChegada = FabricaGeometria.CreatePoint(coordenadas[1]),
            Trajeto = FabricaGeometria.CreateLineString(coordenadas),
            Publica = publica,
            Oficial = true,
            CriadoPorPilotoId = criadoPorPilotoId,
            CriadoEm = DateTimeOffset.UtcNow,
            AtualizadoEm = DateTimeOffset.UtcNow
        };
    }

    private sealed class RotaRepositoryFalso : IRotaRepository
    {
        private readonly Rota? _rota;

        public RotaRepositoryFalso(Rota? rota) => _rota = rota;

        public Task<ResultadoPaginado<RotaResumoLeitura>> ListarVisiveisAsync(
            int pagina,
            int tamanhoPagina,
            FiltroRotasProximas? filtroProximidade,
            Guid? pilotoId,
            CancellationToken cancellationToken)
            => Task.FromResult(new ResultadoPaginado<RotaResumoLeitura>([], pagina, tamanhoPagina, 0));

        public Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(_rota is not null && _rota.Id == id ? _rota : null);

        public Task<bool> ExisteDuplicadaAsync(
            double latitudeLargada,
            double longitudeLargada,
            double latitudeChegada,
            double longitudeChegada,
            double toleranciaMetros,
            bool novaRotaPublica,
            Guid pilotoCriadorId,
            CancellationToken cancellationToken)
            => Task.FromResult(false);

        public Task AdicionarAsync(Rota rota, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class TentativaRepositoryFalso : ITentativaRepository
    {
        public TentativaRota? UltimaAdicionada { get; private set; }

        public Task AdicionarAsync(TentativaRota tentativa, CancellationToken cancellationToken)
        {
            UltimaAdicionada = tentativa;
            return Task.CompletedTask;
        }

        public Task<TentativaRota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(UltimaAdicionada is not null && UltimaAdicionada.Id == id ? UltimaAdicionada : null);
    }

    private sealed class VerificadorCercaFalso : IVerificadorCercaRotaRepository
    {
        private readonly ResultadoPassagemCercas _resultado;

        public VerificadorCercaFalso(ResultadoPassagemCercas resultado) => _resultado = resultado;

        public Task<ResultadoPassagemCercas> VerificarPassagemLargadaChegadaAsync(
            Guid rotaId,
            IReadOnlyList<PontoVerificacaoCerca> pontos,
            CancellationToken cancellationToken)
            => Task.FromResult(_resultado);
    }

    private sealed class ValidadorAntiTrapacaFalso : IValidadorAntiTrapacaService
    {
        private readonly ResultadoAntiTrapaca _resultado;

        public ValidadorAntiTrapacaFalso(ResultadoAntiTrapaca resultado) => _resultado = resultado;

        public Task<ResultadoAntiTrapaca> ValidarAsync(
            ContextoAntiTrapaca contexto,
            CancellationToken cancellationToken)
            => Task.FromResult(_resultado);
    }

    private sealed class PilotoRepositoryFalso : IPilotoRepository
    {
        private readonly Piloto? _piloto;

        public PilotoRepositoryFalso(Piloto? piloto) => _piloto = piloto;

        public Task<Piloto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(_piloto is not null && _piloto.Id == id ? _piloto : null);

        public Task<Piloto?> ObterPorUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken)
            => Task.FromResult(_piloto is not null && _piloto.UsuarioId == usuarioId ? _piloto : null);

        public Task<bool> ExisteApelidoAsync(string apelidoNormalizado, CancellationToken cancellationToken)
            => Task.FromResult(false);

        public Task AdicionarAsync(Piloto piloto, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task AtualizarAsync(Piloto piloto, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class CarroRepositoryFalso : ICarroRepository
    {
        private readonly Carro? _carro;

        public CarroRepositoryFalso(Carro? carro = null) => _carro = carro;

        public Task<IReadOnlyList<Carro>> ListarAtivosPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<Carro>>(_carro is not null && _carro.PilotoId == pilotoId ? [_carro] : []);

        public Task<Carro?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(_carro is not null && _carro.Id == id ? _carro : null);

        public Task<Carro?> ObterPrincipalPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken)
            => Task.FromResult(_carro is not null && _carro.PilotoId == pilotoId && _carro.Principal ? _carro : null);

        public Task AdicionarAsync(Carro carro, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task AtualizarAsync(Carro carro, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task DesmarcarPrincipaisPorPilotoAsync(Guid pilotoId, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class UsuarioAtualFalso : IUsuarioAtual
    {
        public UsuarioAtualFalso(Guid pilotoId, bool estaAutenticado)
        {
            PilotoId = pilotoId;
            EstaAutenticado = estaAutenticado;
        }

        public Guid PilotoId { get; }
        public bool EstaAutenticado { get; }
    }

    private sealed class CacheRankingFalso : ICacheRankingRota
    {
        public int ChamadasInvalidar { get; private set; }
        public Guid? UltimaRotaInvalidada { get; private set; }
        public ClasseCarro? UltimaClasseInvalidada { get; private set; }

        public Task<ResultadoPaginado<ItemRankingRotaLeitura>?> ObterRankingAsync(
            Guid rotaId, int pagina, int tamanhoPagina, ClasseCarro? classe, CancellationToken cancellationToken)
            => Task.FromResult<ResultadoPaginado<ItemRankingRotaLeitura>?>(null);

        public Task<ItemRankingRotaLeitura?> ObterLiderAsync(
            Guid rotaId, ClasseCarro? classe, CancellationToken cancellationToken)
            => Task.FromResult<ItemRankingRotaLeitura?>(null);

        public Task SalvarRankingAsync(
            Guid rotaId, ClasseCarro? classe, IReadOnlyList<ItemRankingRotaLeitura> itens, int totalItens, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task InvalidarRotaAsync(
            Guid rotaId, ClasseCarro? classe, CancellationToken cancellationToken)
        {
            ChamadasInvalidar++;
            UltimaRotaInvalidada = rotaId;
            UltimaClasseInvalidada = classe;
            return Task.CompletedTask;
        }
    }
}
