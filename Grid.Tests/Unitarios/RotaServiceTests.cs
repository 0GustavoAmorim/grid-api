using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.Localizacao.Configuracoes;
using Grid.Application.Modulos.Localizacao.Servicos;
using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using Microsoft.Extensions.Options;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class RotaServiceTests
{
    private static readonly GeometryFactory FabricaGeometria =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    [Fact]
    public async Task ListarPublicasAsync_DeveRetornarRotasMapeadasParaResumo()
    {
        var criadoEm = new DateTimeOffset(2026, 12, 12, 18, 30, 0, TimeSpan.Zero);
        var rota = CriarRotaExemplo(
            id: Guid.Parse("11111111-1111-4111-8111-111111111101"),
            publica: true,
            criadoEm: criadoEm);

        var repositorio = new RotaRepositoryFalso([rota]);
        var service = CriarService(repositorio);
        using var cts = new CancellationTokenSource();

        var resultado = await service.ListarPublicasAsync(1, 20, null, null, null, cts.Token);

        Assert.Equal(cts.Token, repositorio.UltimoCancellationToken);
        Assert.Null(repositorio.UltimoFiltroProximidade);
        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(20, resultado.TamanhoPagina);
        Assert.Equal(1, resultado.TotalItens);
        Assert.Equal(1, resultado.TotalPaginas);
        Assert.False(resultado.TemProximaPagina);
        var item = Assert.Single(resultado.Itens);
        Assert.Null(item.DistanciaAteLargadaMetros);
        Assert.Equal(rota.Id, item.Id);
        Assert.Equal(rota.Nome, item.Nome);
        Assert.Equal(rota.DistanciaMetros, item.DistanciaMetros);
        Assert.Equal(-46.69725, item.PontoLargada.Longitude);
        Assert.Equal(-23.70110, item.PontoLargada.Latitude);
        Assert.Equal(-46.69295, item.PontoChegada.Longitude);
        Assert.Equal(-23.70615, item.PontoChegada.Latitude);
        Assert.Equal(rota.NomeLocalLargada, item.NomeLocalLargada);
        Assert.Equal(rota.NomeLocalChegada, item.NomeLocalChegada);
        Assert.True(item.Oficial);
        Assert.Equal("São Paulo", item.Cidade);
        Assert.Equal("SP", item.Estado);
        Assert.Equal(criadoEm, item.CriadoEm);
    }

    [Fact]
    public async Task ListarPublicasAsync_DeveCalcularMetadadosDePaginacaoCorretamente()
    {
        var criadoEm = new DateTimeOffset(2026, 12, 12, 18, 30, 0, TimeSpan.Zero);
        var rota1 = CriarRotaExemplo(Guid.Parse("11111111-1111-4111-8111-111111111101"), publica: true, criadoEm);
        var rota2 = CriarRotaExemplo(Guid.Parse("11111111-1111-4111-8111-111111111102"), publica: true, criadoEm);
        var rota3 = CriarRotaExemplo(Guid.Parse("11111111-1111-4111-8111-111111111103"), publica: true, criadoEm);

        var repositorio = new RotaRepositoryFalso([rota1, rota2, rota3]);
        var service = CriarService(repositorio);

        var pagina1 = await service.ListarPublicasAsync(1, 2, null, null, null, CancellationToken.None);
        Assert.Equal(1, pagina1.Pagina);
        Assert.Equal(2, pagina1.TamanhoPagina);
        Assert.Equal(3, pagina1.TotalItens);
        Assert.Equal(2, pagina1.TotalPaginas);
        Assert.True(pagina1.TemProximaPagina);
        Assert.Equal(2, pagina1.Itens.Count);

        var pagina2 = await service.ListarPublicasAsync(2, 2, null, null, null, CancellationToken.None);
        Assert.Equal(2, pagina2.Pagina);
        Assert.Equal(2, pagina2.TamanhoPagina);
        Assert.Equal(3, pagina2.TotalItens);
        Assert.Equal(2, pagina2.TotalPaginas);
        Assert.False(pagina2.TemProximaPagina);
        Assert.Single(pagina2.Itens);
    }

    [Fact]
    public async Task ListarPublicasAsync_DeveEnviarFiltroProximidadeEArredondarDistancia_QuandoParametrosForemValidos()
    {
        var rota = CriarRotaExemplo(Guid.NewGuid(), publica: true, DateTimeOffset.UtcNow);
        var repositorio = new RotaRepositoryFalso([rota], distanciaSimuladaMetros: 1234.5678);
        var service = CriarService(repositorio);

        var resultado = await service.ListarPublicasAsync(1, 20, -23.7036, -46.6997, 25.0, CancellationToken.None);

        Assert.NotNull(repositorio.UltimoFiltroProximidade);
        Assert.Equal(-23.7036, repositorio.UltimoFiltroProximidade.Latitude);
        Assert.Equal(-46.6997, repositorio.UltimoFiltroProximidade.Longitude);
        Assert.Equal(25000.0, repositorio.UltimoFiltroProximidade.RaioMetros);
        var item = Assert.Single(resultado.Itens);
        Assert.Equal(1234.57, item.DistanciaAteLargadaMetros);
    }

    [Theory]
    [InlineData(-23.7, null, null)]
    [InlineData(null, -46.7, null)]
    [InlineData(null, null, 10.0)]
    [InlineData(-23.7, null, 10.0)]
    [InlineData(null, -46.7, 10.0)]
    public async Task ListarPublicasAsync_DeveLancarCoordenadasIncompletas_QuandoFaltarLatitudeOuLongitude(
        double? latitude,
        double? longitude,
        double? raioKm)
    {
        var service = CriarService(new RotaRepositoryFalso([]));

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.ListarPublicasAsync(1, 20, latitude, longitude, raioKm, CancellationToken.None));

        Assert.Equal("ROTA.COORDENADAS_INCOMPLETAS", ex.Codigo);
    }

    [Theory]
    [InlineData(-90.1)]
    [InlineData(90.1)]
    [InlineData(double.NaN)]
    public async Task ListarPublicasAsync_DeveLancarLatitudeInvalida_QuandoLatitudeForForaDoIntervalo(double latitudeInvalida)
    {
        var service = CriarService(new RotaRepositoryFalso([]));

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.ListarPublicasAsync(1, 20, latitudeInvalida, -46.7, 10.0, CancellationToken.None));

        Assert.Equal("ROTA.LATITUDE_INVALIDA", ex.Codigo);
    }

    [Theory]
    [InlineData(-180.1)]
    [InlineData(180.1)]
    [InlineData(double.PositiveInfinity)]
    public async Task ListarPublicasAsync_DeveLancarLongitudeInvalida_QuandoLongitudeForForaDoIntervalo(double longitudeInvalida)
    {
        var service = CriarService(new RotaRepositoryFalso([]));

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.ListarPublicasAsync(1, 20, -23.7, longitudeInvalida, 10.0, CancellationToken.None));

        Assert.Equal("ROTA.LONGITUDE_INVALIDA", ex.Codigo);
    }

    [Fact]
    public async Task ListarPublicasAsync_DeveLancarRaioObrigatorio_QuandoCoordenadasSemRaio()
    {
        var service = CriarService(new RotaRepositoryFalso([]));

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.ListarPublicasAsync(1, 20, -23.7, -46.7, null, CancellationToken.None));

        Assert.Equal("ROTA.RAIO_OBRIGATORIO", ex.Codigo);
    }

    [Theory]
    [InlineData(0.5, 100)]
    [InlineData(100.1, 100)]
    [InlineData(51.0, 50)]
    [InlineData(double.NaN, 100)]
    public async Task ListarPublicasAsync_DeveLancarRaioForaDoLimite_QuandoRaioExcederConfiguracao(
        double raioKm,
        double raioMaximoConfigurado)
    {
        var opcoes = new RotasOpcoes { RaioMinimoBuscaKm = 1, RaioMaximoBuscaKm = raioMaximoConfigurado };
        var service = new RotaService(new RotaRepositoryFalso([]), Options.Create(opcoes));

        var ex = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.ListarPublicasAsync(1, 20, -23.7, -46.7, raioKm, CancellationToken.None));

        Assert.Equal("ROTA.RAIO_FORA_DO_LIMITE", ex.Codigo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ListarPublicasAsync_DeveLancarRegraNegocioException_QuandoPaginaForMenorQueUm(int paginaInvalida)
    {
        var repositorio = new RotaRepositoryFalso([]);
        var service = CriarService(repositorio);

        var excecao = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.ListarPublicasAsync(paginaInvalida, 20, null, null, null, CancellationToken.None));

        Assert.Equal("ROTA.PAGINA_INVALIDA", excecao.Codigo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(51)]
    public async Task ListarPublicasAsync_DeveLancarRegraNegocioException_QuandoTamanhoPaginaForInvalido(int tamanhoInvalido)
    {
        var repositorio = new RotaRepositoryFalso([]);
        var service = CriarService(repositorio);

        var excecao = await Assert.ThrowsAsync<RegraNegocioException>(
            () => service.ListarPublicasAsync(1, tamanhoInvalido, null, null, null, CancellationToken.None));

        Assert.Equal("ROTA.TAMANHO_PAGINA_INVALIDO", excecao.Codigo);
    }

    [Fact]
    public async Task ObterPorIdAsync_DeveRetornarDetalhesComTrajetoEmLongitudeLatitude_QuandoRotaPublicaExistir()
    {
        var criadoEm = new DateTimeOffset(2026, 12, 12, 19, 0, 0, TimeSpan.Zero);
        var rota = CriarRotaExemplo(
            id: Guid.Parse("11111111-1111-4111-8111-111111111101"),
            publica: true,
            criadoEm: criadoEm);

        var repositorio = new RotaRepositoryFalso([rota]);
        var service = CriarService(repositorio);
        using var cts = new CancellationTokenSource();

        var detalhe = await service.ObterPorIdAsync(rota.Id, cts.Token);

        Assert.Equal(cts.Token, repositorio.UltimoCancellationToken);
        Assert.Equal(rota.Id, detalhe.Id);
        Assert.Equal(rota.Nome, detalhe.Nome);
        Assert.Equal(rota.Descricao, detalhe.Descricao);
        Assert.Equal(rota.DistanciaMetros, detalhe.DistanciaMetros);
        Assert.Equal(-46.69725, detalhe.PontoLargada.Longitude);
        Assert.Equal(-23.70110, detalhe.PontoLargada.Latitude);
        Assert.Equal(-46.69295, detalhe.PontoChegada.Longitude);
        Assert.Equal(-23.70615, detalhe.PontoChegada.Latitude);
        Assert.Equal(rota.RaioLargadaMetros, detalhe.RaioLargadaMetros);
        Assert.Equal(rota.RaioChegadaMetros, detalhe.RaioChegadaMetros);
        Assert.Equal(rota.ToleranciaDesvioMetros, detalhe.ToleranciaDesvioMetros);
        Assert.Equal(criadoEm, detalhe.CriadoEm);

        Assert.Equal(3, detalhe.Trajeto.Count);
        Assert.Equal(-46.69725, detalhe.Trajeto[0].Longitude);
        Assert.Equal(-23.70110, detalhe.Trajeto[0].Latitude);
        Assert.Equal(-46.69860, detalhe.Trajeto[1].Longitude);
        Assert.Equal(-23.70245, detalhe.Trajeto[1].Latitude);
        Assert.Equal(-46.69295, detalhe.Trajeto[2].Longitude);
        Assert.Equal(-23.70615, detalhe.Trajeto[2].Latitude);
    }

    [Fact]
    public async Task ObterPorIdAsync_DeveLancarRecursoNaoEncontradoException_QuandoRotaNaoExistir()
    {
        var repositorio = new RotaRepositoryFalso([]);
        var service = CriarService(repositorio);
        var idInexistente = Guid.Parse("99999999-9999-4999-8999-999999999999");

        var excecao = await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => service.ObterPorIdAsync(idInexistente, CancellationToken.None));

        Assert.Contains(idInexistente.ToString(), excecao.Message);
    }

    [Fact]
    public async Task ObterPorIdAsync_DeveLancarRecursoNaoEncontradoException_QuandoRotaNaoForPublica()
    {
        var rotaPrivada = CriarRotaExemplo(
            id: Guid.Parse("22222222-2222-4222-8222-222222222201"),
            publica: false,
            criadoEm: DateTimeOffset.UtcNow);

        var repositorio = new RotaRepositoryFalso([rotaPrivada]);
        var service = CriarService(repositorio);

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => service.ObterPorIdAsync(rotaPrivada.Id, CancellationToken.None));
    }

    private static RotaService CriarService(IRotaRepository repositorio)
        => new RotaService(repositorio, Options.Create(new RotasOpcoes()));

    private static Rota CriarRotaExemplo(Guid id, bool publica, DateTimeOffset criadoEm)
    {
        var coordenadas = new[]
        {
            new Coordinate(-46.69725, -23.70110),
            new Coordinate(-46.69860, -23.70245),
            new Coordinate(-46.69295, -23.70615)
        };

        return new Rota
        {
            Id = id,
            Nome = "Interlagos - S do Senna a Reta Oposta",
            Descricao = "Trecho clássico em Interlagos.",
            DistanciaMetros = 1280.00m,
            PontoLargada = FabricaGeometria.CreatePoint(coordenadas[0]),
            PontoChegada = FabricaGeometria.CreatePoint(coordenadas[^1]),
            NomeLocalLargada = "Entrada do S do Senna",
            NomeLocalChegada = "Fim da Reta Oposta",
            Trajeto = FabricaGeometria.CreateLineString(coordenadas),
            RaioLargadaMetros = 25.0,
            RaioChegadaMetros = 25.0,
            ToleranciaDesvioMetros = 35.0,
            Oficial = true,
            Publica = publica,
            Cidade = "São Paulo",
            Estado = "SP",
            CriadoEm = criadoEm,
            AtualizadoEm = criadoEm
        };
    }

    private sealed class RotaRepositoryFalso : IRotaRepository
    {
        private readonly IReadOnlyList<Rota> _rotas;
        private readonly double? _distanciaSimuladaMetros;

        public RotaRepositoryFalso(IReadOnlyList<Rota> rotas, double? distanciaSimuladaMetros = null)
        {
            _rotas = rotas;
            _distanciaSimuladaMetros = distanciaSimuladaMetros;
        }

        public CancellationToken UltimoCancellationToken { get; private set; }
        public FiltroRotasProximas? UltimoFiltroProximidade { get; private set; }

        public Task<ResultadoPaginado<RotaResumoLeitura>> ListarPublicasAsync(
            int pagina,
            int tamanhoPagina,
            FiltroRotasProximas? filtroProximidade,
            CancellationToken cancellationToken)
        {
            UltimoCancellationToken = cancellationToken;
            UltimoFiltroProximidade = filtroProximidade;
            var publicas = _rotas
                .Where(r => r.Publica)
                .OrderByDescending(r => r.Oficial)
                .ThenBy(r => r.Nome)
                .ThenBy(r => r.Id)
                .ToArray();

            IReadOnlyList<RotaResumoLeitura> itens = publicas
                .Skip((pagina - 1) * tamanhoPagina)
                .Take(tamanhoPagina)
                .Select(r => new RotaResumoLeitura(
                    r.Id,
                    r.Nome,
                    r.DistanciaMetros,
                    r.PontoLargada,
                    r.PontoChegada,
                    r.NomeLocalLargada,
                    r.NomeLocalChegada,
                    r.Oficial,
                    r.Cidade,
                    r.Estado,
                    r.CriadoEm,
                    filtroProximidade is not null ? _distanciaSimuladaMetros : null))
                .ToArray();

            return Task.FromResult(new ResultadoPaginado<RotaResumoLeitura>(
                itens,
                pagina,
                tamanhoPagina,
                publicas.Length));
        }

        public Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
        {
            UltimoCancellationToken = cancellationToken;
            var rota = _rotas.FirstOrDefault(r => r.Id == id);
            return Task.FromResult(rota);
        }
    }
}
