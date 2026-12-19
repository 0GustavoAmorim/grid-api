using Grid.Application.Comum.Excecoes;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.Corrida.Servicos;
using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class RankingRotaServiceTests
{
    private static readonly GeometryFactory FabricaGeometria =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    [Fact]
    public async Task ObterRankingAsync_DeveRetornarItensPaginadosMapeados_QuandoRotaPublicaExistir()
    {
        var rotaId = Guid.Parse("11111111-1111-4111-8111-111111111101");
        var rota = CriarRota(rotaId, publica: true);
        var itens = new[]
        {
            CriarItemRanking(1, TimeSpan.FromSeconds(40)),
            CriarItemRanking(2, TimeSpan.FromSeconds(45))
        };

        var service = CriarService(
            new RotaRepositoryFalso(rota),
            new RankingRotaRepositoryFalso(itens, totalItens: 3));

        var resultado = await service.ObterRankingAsync(rotaId, pagina: 1, tamanhoPagina: 2, classe: null, CancellationToken.None);

        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(2, resultado.TamanhoPagina);
        Assert.Equal(3, resultado.TotalItens);
        Assert.Equal(2, resultado.TotalPaginas);
        Assert.True(resultado.TemProximaPagina);
        Assert.Equal(2, resultado.Itens.Count);
        Assert.True(resultado.Itens[0].EhLider);
        Assert.False(resultado.Itens[1].EhLider);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ObterRankingAsync_DeveLancarRegraNegocioException_QuandoPaginaForInvalida(int paginaInvalida)
    {
        var service = CriarService(
            new RotaRepositoryFalso(null),
            new RankingRotaRepositoryFalso([], 0));

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.ObterRankingAsync(Guid.NewGuid(), paginaInvalida, 20, null, CancellationToken.None));

        Assert.Equal("RANKING.PAGINA_INVALIDA", ex.Codigo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task ObterRankingAsync_DeveLancarRegraNegocioException_QuandoTamanhoPaginaForInvalido(int tamanhoInvalido)
    {
        var service = CriarService(
            new RotaRepositoryFalso(null),
            new RankingRotaRepositoryFalso([], 0));

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.ObterRankingAsync(Guid.NewGuid(), 1, tamanhoInvalido, null, CancellationToken.None));

        Assert.Equal("RANKING.TAMANHO_PAGINA_INVALIDO", ex.Codigo);
    }

    [Fact]
    public async Task ObterRankingAsync_DeveLancarRecursoNaoEncontradoException_QuandoRotaNaoExistirOuForPrivada()
    {
        var rotaId = Guid.NewGuid();
        var serviceInexistente = CriarService(
            new RotaRepositoryFalso(null),
            new RankingRotaRepositoryFalso([], 0));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => serviceInexistente.ObterRankingAsync(rotaId, 1, 20, null, CancellationToken.None));

        var servicePrivada = CriarService(
            new RotaRepositoryFalso(CriarRota(rotaId, publica: false)),
            new RankingRotaRepositoryFalso([], 0));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => servicePrivada.ObterRankingAsync(rotaId, 1, 20, null, CancellationToken.None));
    }

    [Fact]
    public async Task ObterLiderAsync_DeveRetornarLider_QuandoRotaPossuirTentativaVerificada()
    {
        var rotaId = Guid.Parse("11111111-1111-4111-8111-111111111101");
        var rota = CriarRota(rotaId, publica: true);
        var lider = CriarItemRanking(1, TimeSpan.FromSeconds(38.5));

        var service = CriarService(
            new RotaRepositoryFalso(rota),
            new RankingRotaRepositoryFalso([lider], totalItens: 1));

        var resposta = await service.ObterLiderAsync(rotaId, classe: null, CancellationToken.None);

        Assert.Equal(rotaId, resposta.RotaId);
        Assert.Equal(rota.Nome, resposta.NomeRota);
        Assert.True(resposta.PossuiLider);
        Assert.NotNull(resposta.Lider);
        Assert.True(resposta.Lider.EhLider);
        Assert.Equal(38.5, resposta.Lider.TempoTotalSegundos);
    }

    [Fact]
    public async Task ObterLiderAsync_DeveRetornarPossuiLiderFalse_QuandoNaoHouverTentativaVerificada()
    {
        var rotaId = Guid.Parse("11111111-1111-4111-8111-111111111101");
        var rota = CriarRota(rotaId, publica: true);

        var service = CriarService(
            new RotaRepositoryFalso(rota),
            new RankingRotaRepositoryFalso([], totalItens: 0));

        var resposta = await service.ObterLiderAsync(rotaId, classe: null, CancellationToken.None);

        Assert.Equal(rotaId, resposta.RotaId);
        Assert.Equal(rota.Nome, resposta.NomeRota);
        Assert.False(resposta.PossuiLider);
        Assert.Null(resposta.Lider);
    }

    [Fact]
    public async Task ObterLiderAsync_DeveLancarRecursoNaoEncontradoException_QuandoRotaNaoExistir()
    {
        var service = CriarService(
            new RotaRepositoryFalso(null),
            new RankingRotaRepositoryFalso([], 0));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => service.ObterLiderAsync(Guid.NewGuid(), classe: null, CancellationToken.None));
    }

    [Fact]
    public async Task ObterMinhasMelhoresTentativasAsync_DeveRetornarTop3EDeltaParaLider_QuandoOutroPilotoForLider()
    {
        var rotaId = Guid.Parse("11111111-1111-4111-8111-111111111101");
        var pilotoId = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1");
        var outroPilotoId = Guid.Parse("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbb2");
        var rota = CriarRota(rotaId, publica: true);

        var lider = CriarItemRanking(1, TimeSpan.FromSeconds(38.1234), outroPilotoId);
        var melhores = new[]
        {
            CriarMelhorTentativa(1, TimeSpan.FromSeconds(40.4567)),
            CriarMelhorTentativa(2, TimeSpan.FromSeconds(42.000)),
            CriarMelhorTentativa(3, TimeSpan.FromSeconds(44.500))
        };

        var rankingRepo = new RankingRotaRepositoryFalso([lider], totalItens: 1, melhores);
        var service = CriarService(new RotaRepositoryFalso(rota), rankingRepo, pilotoId);

        var resposta = await service.ObterMinhasMelhoresTentativasAsync(rotaId, ClasseCarro.B, CancellationToken.None);

        Assert.Equal(ClasseCarro.B, rankingRepo.UltimaClasseFiltro);
        Assert.Equal(3, rankingRepo.UltimoLimite);
        Assert.Equal(ClasseCarro.B, resposta.ClasseFiltro);
        Assert.False(resposta.EhLiderAtual);
        Assert.Equal(38.123, resposta.TempoLiderSegundos);
        Assert.Equal(2.333, resposta.DeltaParaLiderSegundos);
        Assert.Equal(3, resposta.MelhoresTentativas.Count);
        Assert.Equal([1, 2, 3], resposta.MelhoresTentativas.Select(m => m.PosicaoPessoal).ToArray());
    }

    [Fact]
    public async Task ObterMinhasMelhoresTentativasAsync_DeveRetornarEhLiderAtualTrueEDeltaZero_QuandoPilotoForOLider()
    {
        var rotaId = Guid.Parse("11111111-1111-4111-8111-111111111101");
        var pilotoId = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1");
        var rota = CriarRota(rotaId, publica: true);

        var lider = CriarItemRanking(1, TimeSpan.FromSeconds(38.0), pilotoId);
        var melhores = new[] { CriarMelhorTentativa(1, TimeSpan.FromSeconds(38.0)) };

        var service = CriarService(
            new RotaRepositoryFalso(rota),
            new RankingRotaRepositoryFalso([lider], totalItens: 1, melhores),
            pilotoId);

        var resposta = await service.ObterMinhasMelhoresTentativasAsync(rotaId, null, CancellationToken.None);

        Assert.True(resposta.EhLiderAtual);
        Assert.Equal(0.0, resposta.DeltaParaLiderSegundos);
        Assert.Equal(38.0, resposta.TempoLiderSegundos);
    }

    [Fact]
    public async Task ObterMinhasMelhoresTentativasAsync_DeveRetornarListaVaziaEDeltaNull_QuandoPilotoNaoTiverTentativasMasHouverLider()
    {
        var rotaId = Guid.Parse("11111111-1111-4111-8111-111111111101");
        var pilotoId = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1");
        var outroPilotoId = Guid.Parse("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbb2");
        var rota = CriarRota(rotaId, publica: true);
        var lider = CriarItemRanking(1, TimeSpan.FromSeconds(38.0), outroPilotoId);

        var service = CriarService(
            new RotaRepositoryFalso(rota),
            new RankingRotaRepositoryFalso([lider], totalItens: 1, []),
            pilotoId);

        var resposta = await service.ObterMinhasMelhoresTentativasAsync(rotaId, null, CancellationToken.None);

        Assert.Empty(resposta.MelhoresTentativas);
        Assert.Equal(38.0, resposta.TempoLiderSegundos);
        Assert.Null(resposta.DeltaParaLiderSegundos);
        Assert.False(resposta.EhLiderAtual);
    }

    [Fact]
    public async Task ObterMinhasMelhoresTentativasAsync_DeveLancarRecursoNaoEncontrado_QuandoRotaNaoExistirOuForPrivada()
    {
        var rotaId = Guid.NewGuid();
        var serviceInexistente = CriarService(
            new RotaRepositoryFalso(null),
            new RankingRotaRepositoryFalso([], 0));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => serviceInexistente.ObterMinhasMelhoresTentativasAsync(rotaId, null, CancellationToken.None));

        var servicePrivada = CriarService(
            new RotaRepositoryFalso(CriarRota(rotaId, publica: false)),
            new RankingRotaRepositoryFalso([], 0));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => servicePrivada.ObterMinhasMelhoresTentativasAsync(rotaId, null, CancellationToken.None));
    }

    [Fact]
    public async Task EndpointsPrivados_DevemPermitirCriadorERecusarTerceiro_AntiIdor()
    {
        var criadorId = Guid.NewGuid();
        var terceiroId = Guid.NewGuid();
        var rotaId = Guid.NewGuid();
        var rotaPrivada = CriarRota(rotaId, publica: false, criadoPorPilotoId: criadorId);
        var lider = CriarItemRanking(1, TimeSpan.FromSeconds(40), criadorId);

        var serviceCriador = CriarService(
            new RotaRepositoryFalso(rotaPrivada),
            new RankingRotaRepositoryFalso([lider], totalItens: 1, [CriarMelhorTentativa(1, TimeSpan.FromSeconds(40))]),
            criadorId);

        var rankingCriador = await serviceCriador.ObterRankingAsync(rotaId, 1, 10, null, CancellationToken.None);
        Assert.Single(rankingCriador.Itens);
        Assert.True((await serviceCriador.ObterLiderAsync(rotaId, null, CancellationToken.None)).PossuiLider);
        Assert.True((await serviceCriador.ObterMinhasMelhoresTentativasAsync(rotaId, null, CancellationToken.None)).EhLiderAtual);

        var serviceTerceiro = CriarService(
            new RotaRepositoryFalso(rotaPrivada),
            new RankingRotaRepositoryFalso([lider], totalItens: 1),
            terceiroId);

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => serviceTerceiro.ObterRankingAsync(rotaId, 1, 10, null, CancellationToken.None));
        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => serviceTerceiro.ObterLiderAsync(rotaId, null, CancellationToken.None));
        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => serviceTerceiro.ObterMinhasMelhoresTentativasAsync(rotaId, null, CancellationToken.None));
    }

    private static RankingRotaService CriarService(
        IRotaRepository rotaRepository,
        IRankingRotaRepository rankingRepository,
        Guid? pilotoId = null,
        bool estaAutenticado = true)
        => new RankingRotaService(
            rotaRepository,
            rankingRepository,
            new UsuarioAtualFalso(pilotoId ?? Guid.NewGuid(), estaAutenticado));

    private static ItemRankingRotaLeitura CriarItemRanking(int posicao, TimeSpan tempo, Guid? pilotoId = null)
        => new ItemRankingRotaLeitura(
            Posicao: posicao,
            TentativaId: Guid.NewGuid(),
            PilotoId: pilotoId ?? Guid.NewGuid(),
            ApelidoPiloto: null,
            TempoTotal: tempo,
            VelocidadeMediaKmh: 110.0,
            VelocidadeMaximaKmh: 170.0,
            ZeroACemSegundos: 5.1,
            RegistradaEm: DateTimeOffset.UtcNow,
            ClasseCarro: ClasseCarro.B,
            ModeloCarro: "Honda Civic Si");

    private static MelhorTentativaPilotoLeitura CriarMelhorTentativa(int posicaoPessoal, TimeSpan tempo)
        => new MelhorTentativaPilotoLeitura(
            PosicaoPessoal: posicaoPessoal,
            TentativaId: Guid.NewGuid(),
            TempoTotal: tempo,
            VelocidadeMediaKmh: 108.0,
            VelocidadeMaximaKmh: 168.0,
            ZeroACemSegundos: 5.3,
            RegistradaEm: DateTimeOffset.UtcNow,
            ClasseCarro: ClasseCarro.B,
            ModeloCarro: "Honda Civic Si");

    private static Rota CriarRota(Guid id, bool publica, Guid? criadoPorPilotoId = null)
    {
        var coordenadas = new[]
        {
            new Coordinate(-46.69725, -23.70110),
            new Coordinate(-46.69295, -23.70615)
        };

        return new Rota
        {
            Id = id,
            Nome = "Interlagos - S do Senna a Reta Oposta",
            DistanciaMetros = 1280.00m,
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

    private sealed class RankingRotaRepositoryFalso : IRankingRotaRepository
    {
        private readonly IReadOnlyList<ItemRankingRotaLeitura> _itens;
        private readonly int _totalItens;
        private readonly IReadOnlyList<MelhorTentativaPilotoLeitura> _melhoresPiloto;

        public RankingRotaRepositoryFalso(
            IReadOnlyList<ItemRankingRotaLeitura> itens,
            int totalItens,
            IReadOnlyList<MelhorTentativaPilotoLeitura>? melhoresPiloto = null)
        {
            _itens = itens;
            _totalItens = totalItens;
            _melhoresPiloto = melhoresPiloto ?? [];
        }

        public ClasseCarro? UltimaClasseFiltro { get; private set; }
        public int UltimoLimite { get; private set; }

        public Task<ResultadoPaginado<ItemRankingRotaLeitura>> ObterRankingAsync(
            Guid rotaId,
            int pagina,
            int tamanhoPagina,
            ClasseCarro? classe,
            CancellationToken cancellationToken)
            => Task.FromResult(new ResultadoPaginado<ItemRankingRotaLeitura>(_itens, pagina, tamanhoPagina, _totalItens));

        public Task<ItemRankingRotaLeitura?> ObterLiderAsync(
            Guid rotaId,
            ClasseCarro? classe,
            CancellationToken cancellationToken)
            => Task.FromResult(_itens.FirstOrDefault());

        public Task<IReadOnlyList<MelhorTentativaPilotoLeitura>> ObterMelhoresTentativasPilotoAsync(
            Guid rotaId,
            Guid pilotoId,
            ClasseCarro? classe,
            int limite,
            CancellationToken cancellationToken)
        {
            UltimaClasseFiltro = classe;
            UltimoLimite = limite;
            return Task.FromResult(_melhoresPiloto);
        }
    }
}
