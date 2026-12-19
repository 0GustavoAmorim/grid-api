using Grid.Application.Comum.Excecoes;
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

        var service = new RankingRotaService(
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
        var service = new RankingRotaService(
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
        var service = new RankingRotaService(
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
        var serviceInexistente = new RankingRotaService(
            new RotaRepositoryFalso(null),
            new RankingRotaRepositoryFalso([], 0));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => serviceInexistente.ObterRankingAsync(rotaId, 1, 20, null, CancellationToken.None));

        var servicePrivada = new RankingRotaService(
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

        var service = new RankingRotaService(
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

        var service = new RankingRotaService(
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
        var service = new RankingRotaService(
            new RotaRepositoryFalso(null),
            new RankingRotaRepositoryFalso([], 0));

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => service.ObterLiderAsync(Guid.NewGuid(), classe: null, CancellationToken.None));
    }

    private static ItemRankingRotaLeitura CriarItemRanking(int posicao, TimeSpan tempo)
        => new ItemRankingRotaLeitura(
            Posicao: posicao,
            TentativaId: Guid.NewGuid(),
            PilotoId: Guid.NewGuid(),
            ApelidoPiloto: null,
            TempoTotal: tempo,
            VelocidadeMediaKmh: 110.0,
            VelocidadeMaximaKmh: 170.0,
            ZeroACemSegundos: 5.1,
            RegistradaEm: DateTimeOffset.UtcNow,
            ClasseCarro: ClasseCarro.B,
            ModeloCarro: "Honda Civic Si");

    private static Rota CriarRota(Guid id, bool publica)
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
            CriadoEm = DateTimeOffset.UtcNow,
            AtualizadoEm = DateTimeOffset.UtcNow
        };
    }

    private sealed class RotaRepositoryFalso : IRotaRepository
    {
        private readonly Rota? _rota;

        public RotaRepositoryFalso(Rota? rota) => _rota = rota;

        public Task<ResultadoPaginado<RotaResumoLeitura>> ListarPublicasAsync(
            int pagina,
            int tamanhoPagina,
            FiltroRotasProximas? filtroProximidade,
            CancellationToken cancellationToken)
            => Task.FromResult(new ResultadoPaginado<RotaResumoLeitura>([], pagina, tamanhoPagina, 0));

        public Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(_rota is not null && _rota.Id == id ? _rota : null);
    }

    private sealed class RankingRotaRepositoryFalso : IRankingRotaRepository
    {
        private readonly IReadOnlyList<ItemRankingRotaLeitura> _itens;
        private readonly int _totalItens;

        public RankingRotaRepositoryFalso(IReadOnlyList<ItemRankingRotaLeitura> itens, int totalItens)
        {
            _itens = itens;
            _totalItens = totalItens;
        }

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
    }
}
